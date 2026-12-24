extends Node2D
# side curtain artwork, original livery
func _draw():
 var f=ThemeDB.fallback_font
 var bold=FontVariation.new()
 bold.base_font=f
 bold.variation_embolden=1.1
 bold.spacing_glyph=26
 draw_string(bold,Vector2(1010,520),"NORTH RELAY",HORIZONTAL_ALIGNMENT_LEFT,-1,262,Color.WHITE)
 draw_colored_polygon([Vector2(430,560),Vector2(610,250),Vector2(690,390),Vector2(760,290),Vector2(910,560),Vector2(820,560),Vector2(752,430),Vector2(690,540),Vector2(612,400),Vector2(520,560)],Color.WHITE)
 draw_rect(Rect2(1016,570,2180,14),Color.WHITE)
 draw_string(f,Vector2(1018,660),"HOCHGRAT — WESTFELD — LINDENAU — STORVIK",HORIZONTAL_ALIGNMENT_LEFT,-1,70,Color.WHITE)
 draw_string(f,Vector2(3480,470),"E 26",HORIZONTAL_ALIGNMENT_LEFT,-1,190,Color.WHITE)
