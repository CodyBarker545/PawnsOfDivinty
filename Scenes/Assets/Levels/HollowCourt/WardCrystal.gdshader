shader_type spatial;
render_mode cull_disabled;
uniform vec4 tint : source_color = vec4(0.84,0.83,0.73,1);
varying float facet;
void vertex(){
    float phase=TIME*0.68;
    mat2 spin=mat2(vec2(cos(phase),sin(phase)),vec2(-sin(phase),cos(phase)));
    VERTEX.xz=spin*VERTEX.xz;
    NORMAL.xz=spin*NORMAL.xz;
    VERTEX.y+=.075*sin(TIME*1.52+MODEL_MATRIX[3].x*.26);
    facet=.45+.44*abs(dot(normalize(NORMAL),normalize(vec3(.2,.7,.6))));
}
void fragment(){
    float edge=pow(1.-abs(dot(normalize(NORMAL),normalize(VIEW))),2.5);
    ALBEDO=tint.rgb*(.34+.5*facet);
    EMISSION=tint.rgb*(.32*facet+.78*edge);
    METALLIC=.22;ROUGHNESS=.26;
}
