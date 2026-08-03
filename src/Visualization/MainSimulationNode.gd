extends Node2D

var udp_peer: PacketPeerUDP = PacketPeerUDP.new()
var udp_control: PacketPeerUDP = PacketPeerUDP.new()
var renderers: Dictionary = {}
var hud_label: Label
var camera: Camera2D
var vector_map: Node2D
var pdu_count: int = 0
var demo_timer: float = 0.0

var is_panning: bool = false
var pan_start_pos: Vector2 = Vector2.ZERO
var current_speed_scale: float = 1.0
var is_paused: bool = true # Paused by default on startup so user can stretch screen
var current_weather: String = "MarineFog"

var scenario_data: Dictionary = {}
var origin_lat: float = 32.70
var origin_lon: float = -117.16
var scale_pixels_per_km: float = 12.0 # 12.0 px/km for clear entity spacing

var bat1_shots: int = 0
var bat2_shots: int = 0
var red_asm_launched: bool = false
var viper_last_known_pos: Vector2 = Vector2.ZERO

var current_scenario_path: String = "res://scenarios/red_sea_uss_carney_intercept.json"

var selected_entity_id: int = -1
var inspector_panel: PanelContainer
var inspector_label: RichTextLabel
var inspector_close_btn: Button

var btn_start: Button
var lbl_running: Label
var option_metoc: OptionButton
var option_speed: OptionButton
var option_scenario: OptionButton

const DIS_PORT = 3000
const CONTROL_PORT = 3002

const RendererScript = preload("res://src/Visualization/MilStd2525Renderer.gd")

func _ready():
	hud_label = $UI/HudPanel/Margin/VBox/HudLabel
	camera = $Camera2D
	vector_map = $VectorMap

	inspector_panel = $UI/InspectorPanel
	inspector_label = $UI/InspectorPanel/Margin/VBox/InfoLabel
	inspector_close_btn = $UI/InspectorPanel/Margin/VBox/HBoxTitle/BtnCloseInspector
	if inspector_close_btn:
		inspector_close_btn.pressed.connect(deselect_entity)

	btn_start = $UI/HudPanel/Margin/VBox/HBoxSpeed/BtnStart
	lbl_running = $UI/HudPanel/Margin/VBox/HBoxSpeed/LblRunning
	option_metoc = get_node_or_null("UI/HudPanel/Margin/VBox/HBoxMetoc/OptionMetoc")
	option_speed = get_node_or_null("UI/HudPanel/Margin/VBox/HBoxSpeed/OptionSpeed")
	option_scenario = get_node_or_null("UI/HudPanel/Margin/VBox/HBoxMetoc/OptionScenario")

	var cmd_args = OS.get_cmdline_args()
	for i in range(cmd_args.size()):
		if cmd_args[i] == "--scenario" and i + 1 < cmd_args.size():
			current_scenario_path = cmd_args[i + 1]

	var err = udp_peer.bind(DIS_PORT)
	if err != OK:
		print("[DIS UDP] Warning: Could not bind to port ", DIS_PORT, " (Err: ", err, ")")
	else:
		print("[DIS UDP] Bound to port ", DIS_PORT, " for DIS PDU telemetry")

	# Control Buttons
	if btn_start:
		btn_start.pressed.connect(start_scenario)
	if option_speed:
		option_speed.item_selected.connect(_on_speed_option_selected)
	$UI/HudPanel/Margin/VBox/HBoxSpeed/BtnPause.pressed.connect(toggle_pause)
	$UI/HudPanel/Margin/VBox/HBoxSpeed/BtnReset.pressed.connect(reset_scenario)
	$UI/HudPanel/Margin/VBox/HBoxSpeed/BtnMapToggle.pressed.connect(toggle_map_background)
	var btn_traces = get_node_or_null("UI/HudPanel/Margin/VBox/HBoxSpeed/BtnTracesToggle")
	if btn_traces:
		btn_traces.pressed.connect(toggle_motion_traces)

	# METOC Weather & Scenario Control Dropdowns
	if option_metoc:
		option_metoc.item_selected.connect(_on_metoc_option_selected)
	if option_scenario:
		option_scenario.item_selected.connect(_on_scenario_option_selected)
	$UI/HudPanel/Margin/VBox/HBoxMetoc/BtnScenarioSwitch.pressed.connect(switch_scenario)

	load_scenario_json(current_scenario_path)

	get_tree().root.size_changed.connect(_on_viewport_resized)
	_on_viewport_resized()
	update_running_state_ui()

func _on_speed_option_selected(index: int):
	match index:
		0: set_sim_speed(1.0)
		1: set_sim_speed(2.0)
		2: set_sim_speed(4.0)
		3: set_sim_speed(8.0)
		4: set_sim_speed(16.0)
		5: set_sim_speed(20.0)

func update_speed_dropdown_ui():
	if option_speed:
		match current_speed_scale:
			1.0: option_speed.selected = 0
			2.0: option_speed.selected = 1
			4.0: option_speed.selected = 2
			8.0: option_speed.selected = 3
			16.0: option_speed.selected = 4
			20.0: option_speed.selected = 5

func _on_metoc_option_selected(index: int):
	match index:
		0: set_weather("Clear")
		1: set_weather("MarineFog")
		2: set_weather("HeavyRain")
		3: set_weather("DenseStorm")
		4: set_weather("ModerateEvaporativeDuct")
		5: set_weather("StrongEvaporativeDuct")
		6: set_weather("StrongThermocline")
		7: set_weather("RoughSeaState")
		8: set_weather("ConvergenceZone")

func update_metoc_dropdown_ui():
	if option_metoc:
		match current_weather:
			"Clear": option_metoc.selected = 0
			"MarineFog": option_metoc.selected = 1
			"HeavyRain": option_metoc.selected = 2
			"DenseStorm": option_metoc.selected = 3
			"ModerateEvaporativeDuct": option_metoc.selected = 4
			"StrongEvaporativeDuct": option_metoc.selected = 5
			"StrongThermocline": option_metoc.selected = 6
			"RoughSeaState": option_metoc.selected = 7
			"ConvergenceZone": option_metoc.selected = 8

func _on_scenario_option_selected(index: int):
	match index:
		0: current_scenario_path = "res://scenarios/red_sea_uss_carney_intercept.json"
		1: current_scenario_path = "res://scenarios/red_sea_houthi_uncontested_strike.json"
		2: current_scenario_path = "res://scenarios/taiwan_strait_air_defense.json"
		3: current_scenario_path = "res://scenarios/south_china_sea_asw.json"
		4: current_scenario_path = "res://scenarios/default_air_defense.json"
	reset_scenario_with_path(current_scenario_path)

func update_scenario_dropdown_ui():
	if option_scenario:
		if current_scenario_path.contains("red_sea_uss_carney_intercept"):
			option_scenario.selected = 0
		elif current_scenario_path.contains("red_sea_houthi_uncontested_strike"):
			option_scenario.selected = 1
		elif current_scenario_path.contains("taiwan_strait_air_defense"):
			option_scenario.selected = 2
		elif current_scenario_path.contains("south_china_sea_asw"):
			option_scenario.selected = 3
		else:
			option_scenario.selected = 4

func update_running_state_ui():
	if btn_start and lbl_running:
		btn_start.visible = is_paused
		lbl_running.visible = not is_paused

func deselect_entity():
	if selected_entity_id != -1 and renderers.has(selected_entity_id):
		renderers[selected_entity_id].is_selected = false
		renderers[selected_entity_id].queue_redraw()
	selected_entity_id = -1
	if inspector_panel:
		inspector_panel.visible = false

func select_entity(eid: int):
	if selected_entity_id != -1 and renderers.has(selected_entity_id):
		renderers[selected_entity_id].is_selected = false
		renderers[selected_entity_id].queue_redraw()

	selected_entity_id = eid
	if renderers.has(eid):
		renderers[eid].is_selected = true
		renderers[eid].queue_redraw()

	if inspector_panel:
		inspector_panel.visible = true
	update_inspector_card()

func update_inspector_card():
	if not inspector_label or selected_entity_id == -1 or not renderers.has(selected_entity_id):
		return

	var r = renderers[selected_entity_id]
	var force_str = "[color=#00a8f0]FRIENDLY BLUE[/color]" if r.force_id == 1 else ("[color=#f53333]HOSTILE RED[/color]" if r.force_id == 2 else "[color=#00cc59]NEUTRAL[/color]")
	var status_str = "[color=#f53333]DESTROYED / KILLED[/color]" if r.is_destroyed else "[color=#00cc59]OPERATIONAL[/color]"

	var geo_pos = screen_to_geo(r.position)
	var eff_radar_range_km = (r.radar_max_range_m / 1000.0)
	var eff_eoir_range_km = (r.eoir_max_range_m / 1000.0)
	var metoc_factor = 0.85 if current_weather == "MarineFog" else (0.55 if current_weather == "HeavyRain" else (0.35 if current_weather == "DenseStorm" else 1.0))
	var active_radar_range_km = eff_radar_range_km * metoc_factor

	var wpn_loadout_str = "None"
	if r.missile_name != "":
		wpn_loadout_str = (str(r.missile_count) + "x " if r.missile_count > 0 else "") + r.missile_name
	elif r.entity_name.contains("Carney"):
		wpn_loadout_str = (str(r.missile_count) + "x " if r.missile_count > 0 else "") + "RIM-66 SM-2 Block IIIA MR"
	elif r.entity_name.contains("Patriot"):
		wpn_loadout_str = "8x MIM-104 Patriot PAC-3"
	elif r.entity_name.contains("SkyBow"):
		wpn_loadout_str = "8x Sky Bow III SAM"
	elif r.weapon_max_range_m > 0:
		wpn_loadout_str = (str(r.missile_count) + "x " if r.missile_count > 0 else "") + "Standoff Missile Payload"

	var cm_str = "Nulka Active EW Decoys & Chaff" if r.entity_name.contains("Carney") else ("IR Flares (30 Payload | MAWS Auto)" if r.has_flares else "None")

	var text = "[font_size=15][b]" + r.entity_name + "[/b][/font_size]\n" + \
			   "Affiliation: " + force_str + " | Status: " + status_str + "\n" + \
			   "Domain: " + r.kind_label + " (ID: " + str(r.entity_id) + ")\n" + \
			   "[hr]" + \
			   "[b]📍 GEODETIC POSITION[/b]\n" + \
			   "• Position: " + str(snapped(geo_pos.x, 0.0001)) + "°N, " + str(snapped(geo_pos.y, 0.0001)) + "°E\n" + \
			   "• Canvas Pos: (" + str(int(r.position.x)) + ", " + str(int(r.position.y)) + ") px\n" + \
			   "[hr]" + \
			   "[b]📡 SENSOR & METOC RINGS[/b]\n" + \
			   "• Radar Emitter: " + ("EMITTING (" + str(int(active_radar_range_km)) + " km eff)" if r.radar_emitting else "PASSIVE / OFF") + "\n" + \
			   "• Radar Max Range: " + str(int(eff_radar_range_km)) + " km\n" + \
			   "• EO/IR Thermal Range: " + str(int(eff_eoir_range_km)) + " km\n" + \
			   "• Standoff Jammer: " + ("EMITTING (" + str(int(r.jammer_range_m/1000.0)) + " km)" if r.has_jammer and r.jammer_emitting else "OFF") + "\n" + \
			   "[hr]" + \
			   "[b]🚀 WEAPON & DEFENSIVE PAYLOADS[/b]\n" + \
			   "• Weapon Loadout: " + wpn_loadout_str + "\n" + \
			   "• Engagement Ring: " + (str(int(r.weapon_max_range_m / 1000.0)) + " km" if r.weapon_max_range_m > 0 else "N/A") + "\n" + \
			   "• Countermeasures: " + cm_str

	inspector_label.text = text

func screen_to_geo(pos: Vector2) -> Vector2:
	var viewport_size = get_viewport_rect().size
	var center_x = viewport_size.x / 2.0
	var center_y = viewport_size.y / 2.0

	var delta_x_px = pos.x - center_x
	var delta_y_px = center_y - pos.y

	var delta_lon_km = delta_x_px / scale_pixels_per_km
	var delta_lat_km = delta_y_px / scale_pixels_per_km

	var lat = origin_lat + (delta_lat_km / 111.1)
	var lon = origin_lon + (delta_lon_km / (111.1 * cos(deg_to_rad(origin_lat))))
	return Vector2(lat, lon)

func switch_scenario():
	if current_scenario_path.contains("red_sea_uss_carney_intercept"):
		current_scenario_path = "res://scenarios/red_sea_houthi_uncontested_strike.json"
	elif current_scenario_path.contains("red_sea_houthi_uncontested_strike"):
		current_scenario_path = "res://scenarios/taiwan_strait_air_defense.json"
	elif current_scenario_path.contains("taiwan_strait_air_defense"):
		current_scenario_path = "res://scenarios/south_china_sea_asw.json"
	elif current_scenario_path.contains("south_china_sea_asw"):
		current_scenario_path = "res://scenarios/default_air_defense.json"
	else:
		current_scenario_path = "res://scenarios/red_sea_uss_carney_intercept.json"

	reset_scenario_with_path(current_scenario_path)

func dispense_flares():
	send_control_command("FLARES")
	for strike_id in [201, 202, 203, 204]:
		if renderers.has(strike_id):
			var r = renderers[strike_id]
			if is_instance_valid(r):
				r.flares_dispensing = true
				r.queue_redraw()
				get_tree().create_timer(2.5).timeout.connect(func():
					if is_instance_valid(r):
						r.flares_dispensing = false
						r.queue_redraw()
				)
	print("[Godot Countermeasure] IR Decoy Flares / Active EW Decoys DISPENSED!")

var show_motion_traces: bool = true

func toggle_motion_traces():
	show_motion_traces = not show_motion_traces
	for r in renderers.values():
		if is_instance_valid(r):
			r.show_traces = show_motion_traces
			r.queue_redraw()
	var btn_traces = get_node_or_null("UI/HudPanel/Margin/VBox/HBoxSpeed/BtnTracesToggle")
	if btn_traces:
		btn_traces.text = " 📍 Traces: ON " if show_motion_traces else " 📍 Traces: OFF "
	print("[Godot Constructive Display] Motion Traces ", "ON" if show_motion_traces else "OFF")

func start_scenario():
	is_paused = false
	update_running_state_ui()
	send_control_command("START")
	send_control_command("SPEED:" + str(current_speed_scale))
	print("[Godot UX] Scenario STARTED!")

func reset_scenario(preserve_camera: bool = true):
	reset_scenario_with_path(current_scenario_path, preserve_camera)

func reset_scenario_with_path(path: String, preserve_camera: bool = false):
	send_control_command("LOAD_SCENARIO:" + path)
	send_control_command("RESET")
	demo_timer = 0.0
	is_paused = true
	is_panning = false
	pdu_count = 0
	bat1_shots = 0
	bat2_shots = 0
	red_asm_launched = false
	viper_last_known_pos = Vector2.ZERO
	deselect_entity()

	for r in renderers.values():
		if is_instance_valid(r):
			r.queue_free()
	renderers.clear()

	load_scenario_json(path)
	if not preserve_camera:
		reset_camera_view()
	update_running_state_ui()
	print("[Godot UX] Scenario RESET executed (Preserve Camera: ", preserve_camera, "). Loaded: ", path)

func set_weather(weather: String):
	current_weather = weather
	update_metoc_dropdown_ui()
	send_control_command("WEATHER:" + weather)
	for r in renderers.values():
		r.weather_condition = weather
		r.queue_redraw()
	if selected_entity_id != -1:
		update_inspector_card()
	print("[Godot METOC] Weather updated: ", weather)

func toggle_map_background():
	if vector_map:
		vector_map.visible = !vector_map.visible
		print("[Godot Map] Vector Map Background toggled: ", vector_map.visible)

func load_scenario_json(path: String):
	if FileAccess.file_exists(path):
		var file = FileAccess.open(path, FileAccess.READ)
		var content = file.get_as_text()
		file.close()

		var parsed = JSON.parse_string(content)
		if parsed != null and parsed is Dictionary:
			scenario_data = parsed
			print("[Godot Scenario] Loaded JSON Scenario: ", scenario_data.get("scenario_name", "Unnamed"))

			if scenario_data.has("playbox"):
				var pb = scenario_data["playbox"]
				origin_lat = pb.get("origin_latitude", 32.70)
				origin_lon = pb.get("origin_longitude", -117.16)

			if scenario_data.has("metoc"):
				current_weather = scenario_data["metoc"].get("weather_condition", "MarineFog")
				update_metoc_dropdown_ui()

			update_scenario_dropdown_ui()

			if scenario_data.has("entities"):
				# Clear leftover renderers from prior scenarios
				for r in renderers.values():
					if is_instance_valid(r):
						r.queue_free()
				renderers.clear()

				for e in scenario_data["entities"]:
					var eid = int(e.get("id", 100))
					var ename = String(e.get("name", "Unit"))
					var fid = 1 if String(e.get("affiliation", "Friendly")) == "Friendly" else 2
					var klabel = "UNIT"
					var kind_str = String(e.get("kind", ""))

					if kind_str == "AirDefenseRadar": klabel = "RADAR"
					elif kind_str == "SurfaceToAirMissile": klabel = "SAM"
					elif kind_str == "StrikeAircraft": klabel = "STRIKE"
					elif kind_str == "ReconPlatform": klabel = "RECON"
					else: klabel = "GND"

					var lat = float(e.get("latitude", origin_lat))
					var lon = float(e.get("longitude", origin_lon))
					var rad_emit = bool(e.get("radar_emitting", false))
					var rad_range = float(e.get("radar_max_range_m", 0.0))
					var wpn_range = float(e.get("weapon_max_range_m", 0.0))
					var has_jam = bool(e.get("has_jammer", false))
					var jam_emit = bool(e.get("jammer_emitting", false))
					var jam_power = float(e.get("jammer_power_w", 1000.0))
					var h_flares = bool(e.get("has_flares", false))
					var m_type = String(e.get("missile_type", ""))
					var m_count = int(e.get("missile_count", 0))

					create_or_update_entity(eid, ename, fid, klabel, lat, lon, rad_emit, rad_range, wpn_range, has_jam, jam_emit, jam_power, h_flares, m_type, m_count)

	update_vector_map()

func update_vector_map():
	if vector_map:
		vector_map.origin_lat = origin_lat
		vector_map.origin_lon = origin_lon
		vector_map.scale_pixels_per_km = scale_pixels_per_km
		vector_map.load_vector_geojson("res://assets/maps/natural_earth_50m.json")

func set_sim_speed(speed: float):
	current_speed_scale = speed
	is_paused = false
	update_speed_dropdown_ui()
	update_running_state_ui()
	send_control_command("SPEED:" + str(speed))

func toggle_pause():
	is_paused = !is_paused
	update_running_state_ui()
	send_control_command("PAUSE" if is_paused else "SPEED:" + str(current_speed_scale))

func send_control_command(cmd: String):
	udp_control.set_dest_address("127.0.0.1", CONTROL_PORT)
	udp_control.put_packet(cmd.to_utf8_buffer())

func _on_viewport_resized():
	var viewport_size = get_viewport_rect().size
	if camera and camera.position == Vector2.ZERO:
		camera.position = Vector2(viewport_size.x / 2.0, viewport_size.y / 2.0)
	if vector_map:
		vector_map.queue_redraw()

func _input(event):
	if event is InputEventMagnifyGesture:
		zoom_camera_at_pos(event.factor, event.position)
	elif event is InputEventPanGesture:
		if camera:
			camera.position += event.delta * 8.0 / camera.zoom.x
	elif event is InputEventMouseButton:
		if event.button_index in [MOUSE_BUTTON_LEFT, MOUSE_BUTTON_MIDDLE, MOUSE_BUTTON_RIGHT]:
			if not event.pressed:
				is_panning = false

		if event.button_index == MOUSE_BUTTON_WHEEL_UP and event.pressed:
			zoom_camera_at_pos(1.12, event.position)
		elif event.button_index == MOUSE_BUTTON_WHEEL_DOWN and event.pressed:
			zoom_camera_at_pos(1.0 / 1.12, event.position)
		elif event.button_index == MOUSE_BUTTON_LEFT and event.pressed:
			if get_viewport().gui_get_hovered_control() != null:
				return

			var world_click_pos = get_canvas_transform().affine_inverse() * event.position
			var clicked_entity_id = -1
			var min_dist = 40.0

			for eid in renderers.keys():
				var r = renderers[eid]
				if is_instance_valid(r):
					var dist = r.position.distance_to(world_click_pos)
					if dist < min_dist:
						min_dist = dist
						clicked_entity_id = eid

			if clicked_entity_id != -1:
				select_entity(clicked_entity_id)
			else:
				is_panning = true
				pan_start_pos = event.position
		elif event.button_index == MOUSE_BUTTON_RIGHT and event.pressed:
			if selected_entity_id != -1:
				var world_click_pos = get_canvas_transform().affine_inverse() * event.position
				var geo = screen_to_geo(world_click_pos)
				set_entity_waypoint(selected_entity_id, geo.x, geo.y)
			else:
				deselect_entity()
		elif event.button_index == MOUSE_BUTTON_MIDDLE and event.pressed:
			is_panning = true
			pan_start_pos = event.position
	elif event is InputEventMouseMotion and is_panning:
		if camera:
			var delta = (event.position - pan_start_pos) / camera.zoom.x
			camera.position -= delta
			pan_start_pos = event.position
	elif event is InputEventKey and event.pressed:
		if event.keycode == KEY_ESCAPE:
			deselect_entity()
			is_panning = false
		elif event.shift_pressed and event.keycode == KEY_R:
			reset_scenario()
		elif event.keycode == KEY_E:
			if selected_entity_id != -1:
				manual_engage_target(selected_entity_id)
		elif event.keycode == KEY_F:
			dispense_flares()
		elif event.keycode == KEY_T:
			switch_scenario()
		elif event.keycode in [KEY_1, KEY_KP_1]: set_sim_speed(1.0)
		elif event.keycode in [KEY_2, KEY_KP_2]: set_sim_speed(2.0)
		elif event.keycode in [KEY_4, KEY_KP_4]: set_sim_speed(4.0)
		elif event.keycode in [KEY_8, KEY_KP_8]: set_sim_speed(8.0)
		elif event.keycode in [KEY_6, KEY_KP_6]: set_sim_speed(16.0)
		elif event.keycode in [KEY_0, KEY_KP_0]: set_sim_speed(20.0)
		elif event.keycode in [KEY_P, KEY_SPACE]: toggle_pause()
		elif event.keycode == KEY_M: toggle_map_background()
		elif event.keycode in [KEY_EQUAL, KEY_KP_ADD, KEY_PLUS]: zoom_camera(1.2)
		elif event.keycode in [KEY_MINUS, KEY_KP_SUBTRACT]: zoom_camera(1.0 / 1.2)
		elif event.keycode == KEY_R: reset_camera_view()
		elif event.keycode in [KEY_LEFT, KEY_A]: if camera: camera.position.x -= 40.0 / camera.zoom.x
		elif event.keycode in [KEY_RIGHT, KEY_D]: if camera: camera.position.x += 40.0 / camera.zoom.x
		elif event.keycode in [KEY_UP, KEY_W]: if camera: camera.position.y -= 40.0 / camera.zoom.y
		elif event.keycode in [KEY_DOWN, KEY_S]: if camera: camera.position.y += 40.0 / camera.zoom.y

func manual_engage_target(target_id: int):
	send_control_command("ENGAGE:" + str(target_id))
	print("[Godot UX] Manual SM-2 engagement command sent for Target ID: ", target_id)

func toggle_entity_radar(entity_id: int):
	send_control_command("RADAR:" + str(entity_id))
	print("[Godot UX] Toggle Radar command sent for Entity ID: ", entity_id)

func toggle_entity_jammer(entity_id: int):
	send_control_command("JAMMER:" + str(entity_id))
	print("[Godot UX] Toggle Jammer command sent for Entity ID: ", entity_id)

func set_entity_waypoint(entity_id: int, lat: float, lon: float):
	send_control_command("WAYPOINT:" + str(entity_id) + ":" + str(lat) + ":" + str(lon))
	print("[Godot UX] Waypoint command sent for Entity ID: ", entity_id, " to (", lat, ", ", lon, ")")

func zoom_camera(factor: float):
	if camera:
		var viewport_center = get_viewport_rect().size / 2.0
		zoom_camera_at_pos(factor, viewport_center)

func zoom_camera_at_pos(factor: float, _screen_pos: Vector2):
	if not camera: return
	var old_zoom = camera.zoom
	var new_zoom = old_zoom * factor
	new_zoom.x = clamp(new_zoom.x, 0.02, 12.0)
	new_zoom.y = clamp(new_zoom.y, 0.02, 12.0)

	if new_zoom == old_zoom: return

	var world_mouse_before = camera.get_global_mouse_position()
	camera.zoom = new_zoom
	var world_mouse_after = camera.get_global_mouse_position()
	camera.position += (world_mouse_before - world_mouse_after)

func reset_camera_view():
	if camera:
		camera.zoom = Vector2.ONE
		var viewport_size = get_viewport_rect().size
		camera.position = Vector2(viewport_size.x / 2.0, viewport_size.y / 2.0)

func _process(delta):
	while udp_peer.get_available_packet_count() > 0:
		var packet = udp_peer.get_packet()
		if packet.size() >= 144:
			pdu_count += 1
			parse_and_update_dis_entity(packet)

	if pdu_count == 0:
		animate_demo_entities(delta)

	if selected_entity_id != -1:
		update_inspector_card()

	update_hud()

func decode_double_be(packet: PackedByteArray, offset: int) -> float:
	var b = packet.slice(offset, offset + 8)
	var reverse_b = PackedByteArray([b[7], b[6], b[5], b[4], b[3], b[2], b[1], b[0]])
	return reverse_b.decode_double(0)

func parse_and_update_dis_entity(packet: PackedByteArray):
	var entity_id = (packet[16] << 8) | packet[17]
	var force_id = packet[18]
	var appearance = packet.decode_u32(72)

	var lat = decode_double_be(packet, 48)
	var lon = decode_double_be(packet, 56)
	var alt = decode_double_be(packet, 64)

	var raw_marking_bytes = packet.slice(129, 140)
	var clean_bytes = PackedByteArray()
	for b in raw_marking_bytes:
		if b != 0:
			clean_bytes.append(b)
	var entity_name = clean_bytes.get_string_from_ascii().strip_edges()

	# Automatic Scenario Sync Detection based on live incoming DIS entities
	if pdu_count < 10:
		if entity_name.contains("J20") or entity_name.contains("Taipei") or entity_name.contains("SkyBow") or entity_name.contains("Type055"):
			if not current_scenario_path.contains("taiwan_strait_air_defense"):
				print("[Godot Auto-Sync] Detected Taiwan Strait DIS Entities (", entity_name, ")! Syncing Godot UI to Taiwan Strait...")
				current_scenario_path = "res://scenarios/taiwan_strait_air_defense.json"
				load_scenario_json(current_scenario_path)
				reset_camera_view()
				update_running_state_ui()
		elif entity_name.contains("Carney") or entity_name.contains("Maersk") or entity_name.contains("Quds") or entity_name.contains("Samad"):
			if not current_scenario_path.contains("red_sea"):
				print("[Godot Auto-Sync] Detected Red Sea DIS Entities (", entity_name, ")! Syncing Godot UI to Red Sea...")
				current_scenario_path = "res://scenarios/red_sea_uss_carney_intercept.json"
				load_scenario_json(current_scenario_path)
				reset_camera_view()
				update_running_state_ui()
		elif entity_name.contains("ArleighBurke") or entity_name.contains("P8A") or entity_name.contains("Poseidon") or entity_name.contains("Type093") or entity_name.contains("Type039"):
			if not current_scenario_path.contains("south_china_sea_asw"):
				print("[Godot Auto-Sync] Detected South China Sea ASW DIS Entities (", entity_name, ")! Syncing Godot UI to South China Sea...")
				current_scenario_path = "res://scenarios/south_china_sea_asw.json"
				load_scenario_json(current_scenario_path)
				reset_camera_view()
				update_running_state_ui()

	var is_new_entity = not renderers.has(entity_id)
	var renderer: Node2D
	if not is_new_entity:
		renderer = renderers[entity_id]
	else:
		renderer = Node2D.new()
		renderer.set_script(RendererScript)
		add_child(renderer)
		renderers[entity_id] = renderer

	renderer.set("scale_pixels_per_km", scale_pixels_per_km)
	renderer.set("entity_id", entity_id)
	renderer.set("entity_name", entity_name)
	renderer.set("force_id", force_id)
	renderer.position = geo_to_screen(lat, lon)
	if renderer.has_method("add_history_point"):
		renderer.call("add_history_point", renderer.position)
	# DIS Appearance is at byte offset 84-87 (check both offset 84 LSB and offset 87 MSB for damage/destroyed 0x04, 0x08, 0x18)
	var is_killed_dis = (packet[84] & 0x1C != 0) or (packet[87] & 0x1C != 0)
	renderer.set("is_destroyed", is_killed_dis)

	if is_new_entity:
		if entity_name.contains("Missile") or entity_id >= 300:
			renderer.set("is_in_flight_missile", true)
			renderer.set("kind_label", "MSL")
			if not renderers.has(101):
				renderer.launch_position = geo_to_screen(origin_lat + 0.1, origin_lon - 0.05)
			else:
				renderer.launch_position = renderers[101].position
		elif entity_name.contains("Radar"):
			renderer.kind_label = "RADAR"
			renderer.radar_emitting = true
			renderer.radar_max_range_m = 200000.0
		elif entity_name.contains("SAM") or entity_name.contains("Carney") or entity_name.contains("Bat") or entity_name.contains("SkyBow") or entity_name.contains("Patriot"):
			renderer.kind_label = "SAM"
			renderer.radar_emitting = true
			renderer.radar_max_range_m = 220000.0
			renderer.weapon_max_range_m = 75000.0 if entity_name.contains("Carney") else 70000.0
		elif entity_name.contains("Viper") or entity_name.contains("Strike") or entity_name.contains("J20") or entity_name.contains("LACM") or entity_name.contains("UAV") or entity_name.contains("Samad"):
			renderer.kind_label = "STRIKE"
			renderer.weapon_max_range_m = 20000.0
			renderer.has_eoir_sensor = true
			renderer.eoir_max_range_m = 25000.0
		elif entity_name.contains("Jammer") or entity_name.contains("Recon") or entity_name.contains("Y20"):
			renderer.kind_label = "RECON"
			renderer.has_jammer = true
			renderer.jammer_emitting = true
			renderer.jammer_range_m = 90000.0
			renderer.has_flares = true
		else:
			var dis_domain = packet[13]
			if dis_domain == 2:
				renderer.kind_label = "STRIKE"
				renderer.has_eoir_sensor = true
				renderer.eoir_max_range_m = 25000.0
			else:
				renderer.kind_label = "GND"

	renderer.queue_redraw()

func create_or_update_entity(eid: int, ename: String, fid: int, klabel: String, lat: float, lon: float, rad_emit: bool, rad_range: float, wpn_range: float = 0.0, has_jam: bool = false, jam_emit: bool = false, jam_power: float = 1000.0, h_flares: bool = false, m_type: String = "", m_count: int = 0):
	var renderer: Node2D
	if renderers.has(eid):
		renderer = renderers[eid]
	else:
		renderer = Node2D.new()
		renderer.set_script(RendererScript)
		add_child(renderer)
		renderers[eid] = renderer

	renderer.set("scale_pixels_per_km", scale_pixels_per_km)
	renderer.set("entity_id", eid)
	renderer.set("entity_name", ename)
	renderer.set("force_id", fid)
	renderer.set("kind_label", klabel)
	renderer.set("weather_condition", current_weather)
	renderer.set("radar_emitting", rad_emit)
	renderer.set("radar_max_range_m", rad_range)
	renderer.set("weapon_max_range_m", wpn_range)
	renderer.set("missile_name", m_type)
	renderer.set("missile_count", m_count)
	renderer.set("has_jammer", has_jam)
	renderer.set("jammer_emitting", jam_emit)
	renderer.set("jammer_range_m", 75000.0 * (jam_power / 5000.0))
	renderer.set("has_flares", h_flares)
	renderer.position = geo_to_screen(lat, lon)
	if renderer.has_method("add_history_point"):
		renderer.call("add_history_point", renderer.position)
	renderer.queue_redraw()

func animate_demo_entities(delta: float):
	if is_paused: return
	demo_timer += delta

	var is_taiwan_scenario = current_scenario_path.contains("taiwan")
	var is_red_sea_scenario = current_scenario_path.contains("red_sea")

	var defender_id = 101 if is_red_sea_scenario else 102
	var defender: Node2D = renderers.get(defender_id, null)

	# 1. Update Red Targets Positions & Motion toward Defender / Maersk Detroit Attack Targets
	for strike_id in [201, 202, 203, 204]:
		if renderers.has(strike_id):
			var r = renderers[strike_id]
			if not r.is_destroyed:
				# Target assignment: 201 (LACM) & 204 (UAV) attack Maersk Detroit (102); 202 (LACM) & 203 (UAV) attack Carney (101)
				var attack_target_id = 102 if strike_id in [201, 204] else 101
				var attack_target: Node2D = renderers.get(attack_target_id, defender)
				
				if attack_target != null and is_instance_valid(attack_target) and not attack_target.is_destroyed:
					var dir = (attack_target.position - r.position).normalized()
					var speed_px_s = (1.4 if strike_id in [201, 202] else 0.7) * scale_pixels_per_km
					r.position += dir * speed_px_s * delta * current_speed_scale

					# Check Terminal Proximity Suicide / Standoff Detonation on Blue Asset
					var dist_to_target = r.position.distance_to(attack_target.position)
					if dist_to_target < 22.0:
						r.is_destroyed = true
						r.queue_redraw()
						if attack_target != null and is_instance_valid(attack_target):
							attack_target.is_destroyed = true
							attack_target.queue_redraw()
						print("[Houthi Strike Attack] 💥 " + r.entity_name + " KAMIKAZE IMPACT / DESTROYED " + attack_target.entity_name + "!")
				else:
					if defender != null and is_instance_valid(defender):
						var dir = (defender.position - r.position).normalized()
						var speed_px_s = (1.2 if strike_id in [201, 202] else 0.6) * scale_pixels_per_km
						r.position += dir * speed_px_s * delta * current_speed_scale
					else:
						var delta_lat = (0.004 if is_red_sea_scenario else (-0.003 if is_taiwan_scenario else -0.005)) * delta * current_speed_scale
						var delta_lon = (-0.005 if is_red_sea_scenario else (0.006 if is_taiwan_scenario else -0.004)) * delta * current_speed_scale
						r.position += Vector2(delta_lon * 111.1 * scale_pixels_per_km, -delta_lat * 111.1 * scale_pixels_per_km)
				r.queue_redraw()
				if strike_id == 201:
					viper_last_known_pos = r.position

	# 2. Blue Aegis SAM Multi-Target Autonomous Engagement (METOC "Wet Radome" Attenuation)
	var metoc_factor = 0.85 if current_weather == "MarineFog" else (0.55 if current_weather == "HeavyRain" else (0.35 if current_weather == "DenseStorm" else 1.0))
	var nominal_sam_range_km = (75.0 if is_red_sea_scenario else (70.0 if is_taiwan_scenario else 60.0))
	var sam_wpn_radius = (nominal_sam_range_km * metoc_factor) * scale_pixels_per_km

	if defender != null and is_instance_valid(defender) and not defender.is_destroyed:
		for strike_id in [201, 202, 203, 204]:
			if renderers.has(strike_id):
				var target_unit = renderers[strike_id]
				if not target_unit.is_destroyed:
					var dist = defender.position.distance_to(target_unit.position)
					if dist <= sam_wpn_radius:
						var already_targeted = false
						for r in renderers.values():
							if is_instance_valid(r) and r.is_in_flight_missile and not r.is_destroyed and r.target_entity_id == strike_id:
								already_targeted = true
								break

						if not already_targeted and defender.missile_count > 0:
							bat1_shots += 1
							defender.missile_count -= 1
							var m_id = 300 + bat1_shots
							var m = Node2D.new()
							m.set_script(RendererScript)
							add_child(m)
							m.entity_id = m_id
							m.entity_name = ("SM2-BlockIIIA-" if is_red_sea_scenario else ("Patriot-PAC3-" if is_taiwan_scenario else "SAM-Bat1-")) + str(bat1_shots)
							m.force_id = 1
							m.is_in_flight_missile = true
							m.target_entity_id = strike_id
							m.launch_position = defender.position
							m.position = defender.position
							renderers[m_id] = m
							print("[Godot Air Defense] " + defender.entity_name + " LAUNCHED " + m.entity_name + " targeting " + target_unit.entity_name + " (Eff METOC Range: " + str(int(sam_wpn_radius / scale_pixels_per_km)) + " km | Remaining VLS: " + str(defender.missile_count) + ")!")

	# 3. INDEPENDENT IN-FLIGHT BLUE SAM MISSILE KINEMATICS & CLEANUP
	var missile_list = []
	for r in renderers.values():
		if is_instance_valid(r) and r.is_in_flight_missile and not r.is_destroyed:
			missile_list.append(r)

	for m in missile_list:
		var target_ref = renderers.get(m.target_entity_id, null)
		if target_ref != null and is_instance_valid(target_ref) and not target_ref.is_destroyed:
			var target_pos = target_ref.position
			var is_flares_active = target_ref.flares_dispensing

			var dir = (target_pos - m.position).normalized()
			var sam_speed_px_s = 4.0 * scale_pixels_per_km # High Velocity Mach 3.5 Interceptor

			if is_flares_active:
				target_pos += Vector2(-150, 40)
				dir = (target_pos - m.position).normalized()

			var prev_pos = m.position
			var move_dt = delta * current_speed_scale
			m.position += dir * sam_speed_px_s * move_dt
			m.queue_redraw()

			var dist_to_target = m.position.distance_to(target_pos)
			var closest_seg_pt = Geometry2D.get_closest_point_to_segment(target_pos, prev_pos, m.position)
			var seg_dist = closest_seg_pt.distance_to(target_pos)

			if dist_to_target < 35.0 or seg_dist < 30.0:
				m.is_destroyed = true
				if is_flares_active:
					print("[Godot Countermeasure] Interceptor " + m.entity_name + " decoyed by active EW countermeasures!")
				else:
					target_ref.is_destroyed = true
					target_ref.queue_redraw()
					print("[Godot Intercept] 💥 " + m.entity_name + " HIT AND DESTROYED " + target_ref.entity_name + "!")
				
				# Remove missile from renderers and queue_free so it disappears cleanly
				renderers.erase(m.entity_id)
				m.queue_free()
		else:
			m.is_destroyed = true
			renderers.erase(m.entity_id)
			m.queue_free()

func geo_to_screen(lat: float, lon: float) -> Vector2:
	var viewport_size = get_viewport_rect().size
	var center_x = viewport_size.x / 2.0
	var center_y = viewport_size.y / 2.0

	var delta_lat_km = (lat - origin_lat) * 111.1
	var delta_lon_km = (lon - origin_lon) * 111.1 * cos(deg_to_rad(origin_lat))

	var x = center_x + (delta_lon_km * scale_pixels_per_km)
	var y = center_y - (delta_lat_km * scale_pixels_per_km)

	return Vector2(x, y)

func update_hud():
	if hud_label:
		var status = "DIS LIVE FEED (" + str(pdu_count) + " PDUs)" if pdu_count > 0 else "STANDALONE PREVIEW"
		var speed_text = "PAUSED (READY)" if is_paused else str(int(current_speed_scale)) + "x Speed"
		var sname = scenario_data.get("scenario_name", "Air Defense Scenario")
		hud_label.text = "=== " + sname.to_upper() + " ===\n" + \
						 "Status: " + status + " | State: " + speed_text + " | METOC: " + current_weather + "\n" + \
						 "Controls: [Left-Click] Select Entity | [Right-Click/Esc] Deselect | [T] Scenario | [M] Map"
