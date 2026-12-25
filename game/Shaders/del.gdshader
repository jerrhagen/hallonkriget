// En rörlig del av ett hus som något på huset ligger framför. Dagens ljus läggs på av kartans CanvasModulate, som på de andra delarna.
shader_type canvas_item;

#include "bakom.gdshaderinc"

varying vec2 plats;

void vertex() {
	plats = bakom_plats(VERTEX);
}

void fragment() {
	COLOR.a *= bakom_syns(plats);
}
