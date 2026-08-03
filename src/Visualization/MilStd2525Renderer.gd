extends Node2D

var entity_id: int = 0
var entity_name: String = ""
var force_id: int = 1 # 1 = Friendly (Blue), 2 = Hostile (Red), 3 = Neutral (Green)
var kind_label: String = "UNIT"
var is_destroyed: bool = false
var is_selected: bool = false

# Projection Scale (Pixels per Kilometer)
var scale_pixels_per_km: float = 12.0

# Sensor & Threat Ring Parameters
var radar_emitting: bool = false
var radar_max_range_m: float = 150000.0
var target_detected: bool = false

var has_eoir_sensor: bool = true
var eoir_max_range_m: float = 30000.0

var weapon_max_range_m: float = 0.0
var missile_name: String = ""
var missile_count: int = 0
var has_jammer: bool = false
var jammer_emitting: bool = false
var jammer_range_m: float = 75000.0

var has_flares: bool = false
var flares_dispensing: bool = false

var weather_condition: String = "MarineFog"

# Missile Fly-Out Attributes
var is_in_flight_missile: bool = false
var launch_position: Vector2 = Vector2.ZERO
var target_entity_id: int = 0

# MIL-STD-2525D Standard Palette Colors
const FRIENDLY_BLUE = Color(0.0, 0.66, 0.94)   # MIL-STD-2525D Friendly Cyan/Blue (#00A8F0)
const HOSTILE_RED = Color(0.96, 0.20, 0.20)     # MIL-STD-2525D Hostile Crimson Red (#F53333)
const NEUTRAL_GREEN = Color(0.0, 0.80, 0.35)   # MIL-STD-2525D Neutral Green (#00CC59)
const ICON_FILL = Color(0.06, 0.09, 0.14, 0.88) # Dark Tactical Translucent Fill

# Constructive Simulation Motion Trace / Breadcrumb Trail Attributes (AFSIM / OneSAF / JSAF style)
var show_traces: bool = true
var position_history: Array[Vector2] = []
const MAX_HISTORY_POINTS: int = 60
var last_recorded_pos: Vector2 = Vector2(-99999, -99999)

func add_history_point(global_pos: Vector2):
	if not show_traces or is_destroyed:
		return
	if last_recorded_pos.distance_to(global_pos) >= 2.0:
		position_history.append(global_pos)
		last_recorded_pos = global_pos
		if position_history.size() > MAX_HISTORY_POINTS:
			position_history.pop_front()
		queue_redraw()

func clear_history_traces():
	position_history.clear()
	last_recorded_pos = Vector2(-99999, -99999)
	queue_redraw()

func _draw():
	var center = Vector2.ZERO

	# 0. Render Constructive Motion Trace Line & Breadcrumb Nodes (JSAF / AFSIM / OneSAF Style)
	if show_traces and position_history.size() > 1 and not is_destroyed:
		var trace_color = HOSTILE_RED if force_id == 2 else (FRIENDLY_BLUE if force_id == 1 else NEUTRAL_GREEN)
		if is_in_flight_missile:
			trace_color = Color(1.0, 0.7, 0.2)
		
		var pts_count = position_history.size()
		for i in range(pts_count - 1):
			var p1_local = to_local(position_history[i])
			var p2_local = to_local(position_history[i + 1])
			
			# Dynamic fading opacity from tail (oldest) to head (newest)
			var alpha = lerp(0.15, 0.85, float(i) / float(pts_count))
			var col = Color(trace_color.r, trace_color.g, trace_color.b, alpha)
			
			# Draw smooth motion trace line segment
			draw_line(p1_local, p2_local, col, 2.0)
			
			# Draw AFSIM / OneSAF tactical breadcrumb node dot every 4 points
			if i % 4 == 0:
				draw_circle(p1_local, 2.5, Color(col.r, col.g, col.b, alpha * 0.9))

	# 1. In-Flight Missile Fly-Out Rendering
	if is_in_flight_missile and not is_destroyed:
		var local_launch_pos = to_local(launch_position)
		var trail_color = HOSTILE_RED if force_id == 2 else FRIENDLY_BLUE
		draw_line(local_launch_pos, center, Color(trail_color.r, trail_color.g, trail_color.b, 0.85), 2.5)

		# MIL-STD-2525D Missile Symbol (Chevron & Shaft)
		var m_size = 10.0
		var m_color = HOSTILE_RED if force_id == 2 else Color(1.0, 0.84, 0.0)
		
		var m_pts = PackedVector2Array([
			center + Vector2(0, -m_size * 1.2),
			center + Vector2(m_size * 0.6, m_size * 0.8),
			center + Vector2(0, m_size * 0.3),
			center + Vector2(-m_size * 0.6, m_size * 0.8)
		])
		draw_colored_polygon(m_pts, m_color)
		draw_polyline(PackedVector2Array([m_pts[0], m_pts[1], m_pts[2], m_pts[3], m_pts[0]]), Color.WHITE, 1.5)
		draw_string(ThemeDB.fallback_font, center + Vector2(-18, -14), "🚀 " + entity_name, HORIZONTAL_ALIGNMENT_LEFT, -1, 10, m_color)
		return

	# 2. Interception / Explosion Blast Mark for Destroyed Targets
	if is_destroyed:
		draw_circle(center, 20.0, Color(1.0, 0.2, 0.1, 0.35))
		draw_arc(center, 26.0, 0, TAU, 32, Color(1.0, 0.6, 0.0, 0.8), 2.0)
		draw_line(center + Vector2(-12, -12), center + Vector2(12, 12), Color.RED, 3.0)
		draw_line(center + Vector2(12, -12), center + Vector2(-12, 12), Color.RED, 3.0)
		draw_string(ThemeDB.fallback_font, center + Vector2(-18, 4), "💥 KILLED", HORIZONTAL_ALIGNMENT_LEFT, -1, 11, Color(1.0, 0.4, 0.2))
		return

	# 3. Clean Tactical Rings (Exactly One Detection Ring + One Engagement Ring max)
	
	# A) ONE Detection Ring (Green - Primary Radar or Optical Sensor Boundary)
	var det_range = radar_max_range_m if radar_emitting else (eoir_max_range_m if has_eoir_sensor else 0.0)
	if det_range > 0:
		var det_radius = (det_range / 1000.0) * scale_pixels_per_km
		var det_color = Color(1.0, 0.84, 0.0, 0.55) if target_detected else Color(0.1, 0.9, 0.45, 0.45)
		draw_arc(center, det_radius, 0, TAU, 64, det_color, 3.0)

	# B) ONE Weapons Engagement Ring (Red - Offensive/Defensive Weapon Maximum Range adjusted for METOC Wet Radome Attenuation)
	if weapon_max_range_m > 0:
		var metoc_factor = 0.85 if weather_condition == "MarineFog" else (0.55 if weather_condition == "HeavyRain" else (0.35 if weather_condition == "DenseStorm" else 1.0))
		var eff_wpn_range_m = weapon_max_range_m * metoc_factor
		var wpn_radius = (eff_wpn_range_m / 1000.0) * scale_pixels_per_km
		var wpn_color = Color(0.95, 0.25, 0.25, 0.50)
		draw_arc(center, wpn_radius, 0, TAU, 64, wpn_color, 3.0)

	# 4. IR Decoy Flare Particles
	if flares_dispensing:
		for i in range(4):
			var offset = center + Vector2(-25 - (i * 12), (8 if i % 2 == 0 else -8))
			draw_circle(offset, 4.5 - (i * 0.6), Color(1.0, 0.6, 0.1, 0.9 - (i * 0.2)))
			draw_circle(offset, 2.0, Color(1.0, 0.9, 0.4, 1.0))
		draw_string(ThemeDB.fallback_font, center + Vector2(-40, 28), "🔥 FLARES DECOY", HORIZONTAL_ALIGNMENT_LEFT, -1, 10, Color.ORANGE)

	# 5. Authentic MIL-STD-2525D Standard Frames & Function Glyphs
	var frame_color = FRIENDLY_BLUE if force_id == 1 else (HOSTILE_RED if force_id == 2 else NEUTRAL_GREEN)
	var is_air = (kind_label == "STRIKE" or kind_label == "RECON" or kind_label == "AIR")

	draw_milstd_2525d_frame(center, force_id, is_air, frame_color)
	draw_milstd_2525d_function_glyph(center, kind_label, frame_color)
	draw_milstd_2525d_amplifiers(center, entity_name, kind_label, frame_color)

	# 6. Selection Reticle
	if is_selected:
		var sel_r = 38.0
		draw_arc(center, sel_r, 0, TAU, 32, Color(1.0, 0.84, 0.0, 0.95), 2.5)
		draw_line(center + Vector2(-sel_r - 6, 0), center + Vector2(-sel_r + 6, 0), Color.YELLOW, 2.0)
		draw_line(center + Vector2(sel_r - 6, 0), center + Vector2(sel_r + 6, 0), Color.YELLOW, 2.0)
		draw_line(center + Vector2(0, -sel_r - 6), center + Vector2(0, -sel_r + 6), Color.YELLOW, 2.0)
		draw_line(center + Vector2(0, sel_r - 6), center + Vector2(0, sel_r + 6), Color.YELLOW, 2.0)

func draw_milstd_2525d_frame(center: Vector2, affiliation: int, is_air_domain: bool, color: Color):
	var size = 26.0

	if is_air_domain:
		if affiliation == 1:
			# MIL-STD-2525D Friendly Air: Arch / Curved Top Dome
			var arc_pts = PackedVector2Array()
			var radius = size * 1.1
			var steps = 16
			for i in range(steps + 1):
				var angle = PI + (i * PI / steps)
				arc_pts.append(center + Vector2(cos(angle) * radius, sin(angle) * radius * 0.85 + 4))
			arc_pts.append(center + Vector2(radius, size * 0.7))
			arc_pts.append(center + Vector2(-radius, size * 0.7))

			draw_colored_polygon(arc_pts, ICON_FILL)
			draw_polyline(arc_pts, color, 3.0)
		else:
			# MIL-STD-2525D Hostile Air: Pointed Peak Top Hat / Diamond
			var air_diamond = PackedVector2Array([
				center + Vector2(0, -size * 1.3),
				center + Vector2(size * 1.25, size * 0.1),
				center + Vector2(0, size * 1.0),
				center + Vector2(-size * 1.25, size * 0.1)
			])
			draw_colored_polygon(air_diamond, ICON_FILL)
			draw_polyline(PackedVector2Array([air_diamond[0], air_diamond[1], air_diamond[2], air_diamond[3], air_diamond[0]]), color, 3.0)
	else:
		if affiliation == 1:
			# MIL-STD-2525D Friendly Surface/Land: Solid Rectangle
			var rect = Rect2(center - Vector2(size * 1.1, size * 0.8), Vector2(size * 2.2, size * 1.6))
			draw_rect(rect, ICON_FILL, true)
			draw_rect(rect, color, false, 3.0)
		else:
			# MIL-STD-2525D Hostile Surface/Land: Solid Diamond
			var diamond = PackedVector2Array([
				center + Vector2(0, -size * 1.2),
				center + Vector2(size * 1.2, 0),
				center + Vector2(0, size * 1.2),
				center + Vector2(-size * 1.2, 0)
			])
			draw_colored_polygon(diamond, ICON_FILL)
			draw_polyline(PackedVector2Array([diamond[0], diamond[1], diamond[2], diamond[3], diamond[0]]), color, 3.0)

func draw_milstd_2525d_function_glyph(center: Vector2, kind: String, color: Color):
	match kind:
		"RADAR":
			# MIL-STD-2525D Radar Dish & Concentric RF Radiating Waves
			draw_arc(center + Vector2(0, 4), 10.0, -PI * 0.7, -PI * 0.3, 16, color, 2.5)
			draw_line(center + Vector2(0, 4), center + Vector2(0, -6), color, 2.5)
			draw_line(center + Vector2(-8, 8), center + Vector2(8, 8), color, 2.5)
			# Radiating RF arcs
			draw_arc(center + Vector2(0, -6), 6.0, -PI * 0.8, -PI * 0.2, 12, color, 1.5)
			draw_arc(center + Vector2(0, -6), 11.0, -PI * 0.8, -PI * 0.2, 12, color, 1.5)

		"SAM":
			# MIL-STD-2525D Surface-to-Air Missile: Upward Missile Chevron & Base
			var chevron = PackedVector2Array([
				center + Vector2(0, -12),
				center + Vector2(7, 2),
				center + Vector2(0, -3),
				center + Vector2(-7, 2)
			])
			draw_colored_polygon(chevron, color)
			draw_line(center + Vector2(0, -3), center + Vector2(0, 10), color, 2.5)
			draw_line(center + Vector2(-8, 10), center + Vector2(8, 10), color, 2.5)

		"STRIKE":
			# MIL-STD-2525D Fixed-Wing Fighter Aircraft Silhouette
			draw_line(center + Vector2(0, -12), center + Vector2(0, 10), color, 2.5)
			# Swept main wings
			var wings = PackedVector2Array([
				center + Vector2(0, -4),
				center + Vector2(14, 4),
				center + Vector2(0, 2),
				center + Vector2(-14, 4)
			])
			draw_colored_polygon(wings, color)
			# Tail horizontal stabilizer
			draw_line(center + Vector2(-7, 8), center + Vector2(7, 8), color, 2.0)

		"RECON":
			# MIL-STD-2525D Electronic Warfare (EW) / Recon: Dual Lightning Bolts
			var bolt1 = PackedVector2Array([
				center + Vector2(-6, -10),
				center + Vector2(-2, -2),
				center + Vector2(-5, -2),
				center + Vector2(-1, 8)
			])
			var bolt2 = PackedVector2Array([
				center + Vector2(2, -10),
				center + Vector2(6, -2),
				center + Vector2(3, -2),
				center + Vector2(7, 8)
			])
			draw_polyline(bolt1, color, 2.0)
			draw_polyline(bolt2, color, 2.0)

		"GND":
			# MIL-STD-2525D Tracked Armor Vehicle Oval Capsule
			draw_arc(center + Vector2(-6, 0), 6.0, PI * 0.5, PI * 1.5, 16, color, 2.0)
			draw_arc(center + Vector2(6, 0), 6.0, -PI * 0.5, PI * 0.5, 16, color, 2.0)
			draw_line(center + Vector2(-6, -6), center + Vector2(6, -6), color, 2.0)
			draw_line(center + Vector2(-6, 6), center + Vector2(6, 6), color, 2.0)
			draw_circle(center, 3.0, color)

func draw_milstd_2525d_amplifiers(center: Vector2, name: String, kind: String, color: Color):
	var size = 26.0
	
	# Top-Left Amplifier (Field V - Mandatory MIL-STD-2525 Designation)
	var type_code = "RAD" if kind == "RADAR" else ("SAM" if kind == "SAM" else ("FW" if kind == "STRIKE" else ("EW" if kind == "RECON" else "ARM")))
	draw_string(ThemeDB.fallback_font, center + Vector2(-size * 1.4, -size * 0.9), type_code, HORIZONTAL_ALIGNMENT_LEFT, -1, 10, color)

	# Bottom-Right / Center Amplifier (Field T - Unique Designation ID)
	draw_string(ThemeDB.fallback_font, center + Vector2(-size * 1.1, size * 1.6), name, HORIZONTAL_ALIGNMENT_LEFT, -1, 11, Color.WHITE)
