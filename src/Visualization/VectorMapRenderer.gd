extends Node2D

var origin_lat: float = 32.0
var origin_lon: float = -117.0
var scale_pixels_per_km: float = 12.0

var land_polygons: Array = []
var border_polylines: Array = []

const OCEAN_COLOR = Color(0.04, 0.07, 0.12)  # Deep Navy Ocean
const LAND_COLOR = Color(0.12, 0.16, 0.23)   # Dark Tactical Charcoal Land
const COAST_COLOR = Color(0.23, 0.51, 0.96)  # High-Contrast Cyan Coastline
const BORDER_COLOR = Color(0.40, 0.46, 0.55) # Muted Slate Country Border

func load_vector_geojson(json_path: String):
	if not FileAccess.file_exists(json_path):
		print("[Vector Map] Error: File not found: ", json_path)
		return

	var file = FileAccess.open(json_path, FileAccess.READ)
	var content = file.get_as_text()
	file.close()

	var data = JSON.parse_string(content)
	if not data is Dictionary: return

	land_polygons.clear()
	border_polylines.clear()

	# Process Landmasses
	if data.has("land") and data["land"].has("features"):
		for feat in data["land"]["features"]:
			var rings = extract_rings(feat.get("geometry", {}))
			for ring in rings:
				if ring.size() >= 3:
					land_polygons.append(ring)

	# Process Country Borders
	if data.has("countries") and data["countries"].has("features"):
		for feat in data["countries"]["features"]:
			var rings = extract_rings(feat.get("geometry", {}))
			for ring in rings:
				if ring.size() >= 2:
					border_polylines.append(ring)

	print("[Vector Map] Loaded ", land_polygons.size(), " landmass coastlines & ", border_polylines.size(), " country border segments.")
	queue_redraw()

func extract_rings(geom: Dictionary) -> Array:
	var rings = []
	if not geom.has("type") or not geom.has("coordinates"): return rings
	var gtype = geom["type"]
	var coords = geom["coordinates"]

	if gtype == "Polygon":
		for ring in coords:
			rings.append(coords_to_latlon_array(ring))
	elif gtype == "MultiPolygon":
		for poly in coords:
			for ring in poly:
				rings.append(coords_to_latlon_array(ring))
	return rings

func coords_to_latlon_array(ring: Array) -> PackedVector2Array:
	var arr = PackedVector2Array()
	for pt in ring:
		if pt is Array and pt.size() >= 2:
			arr.append(Vector2(float(pt[0]), float(pt[1])))
	return arr

func geo_to_local(lon: float, lat: float) -> Vector2:
	var viewport_size = get_viewport_rect().size
	var center_x = viewport_size.x / 2.0
	var center_y = viewport_size.y / 2.0

	var delta_lat_km = (lat - origin_lat) * 111.1
	var delta_lon_km = (lon - origin_lon) * 111.1 * cos(deg_to_rad(origin_lat))

	var x = center_x + (delta_lon_km * scale_pixels_per_km)
	var y = center_y - (delta_lat_km * scale_pixels_per_km)

	return Vector2(x, y)

func _draw():
	# 1. Render Native Resolution-Independent GPU Vector Landmass Polygons & Coastlines
	for ring in land_polygons:
		var poly = PackedVector2Array()
		for pt in ring:
			poly.append(geo_to_local(pt.x, pt.y))

		if poly.size() >= 3:
			if Geometry2D.triangulate_polygon(poly).size() > 0:
				draw_colored_polygon(poly, LAND_COLOR)
			draw_polyline(poly, COAST_COLOR, 1.5, true)

	# 2. Render Native Resolution-Independent GPU Vector Country Borders
	for ring in border_polylines:
		var line = PackedVector2Array()
		for pt in ring:
			line.append(geo_to_local(pt.x, pt.y))

		if line.size() >= 2:
			draw_polyline(line, BORDER_COLOR, 1.0, true)
