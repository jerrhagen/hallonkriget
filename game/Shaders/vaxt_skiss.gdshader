// Trädet som någon står bakom (Undergrowth.cs). Ett eget material, så att skogen i övrigt inte betalar för det.
shader_type canvas_item;
render_mode unshaded;

#define SKISS
uniform float barrtrad = 0.0; // 1 för en gran, en tall eller en en: tonens alfa säger både det och hur mycket som är målat
#include "vaxt_lov.gdshaderinc"
