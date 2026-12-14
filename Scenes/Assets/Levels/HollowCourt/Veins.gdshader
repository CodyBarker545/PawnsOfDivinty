shader_type spatial;
render_mode cull_disabled;
varying vec3 wp;
void vertex(){wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
void fragment(){
    float beat=.5+.5*sin(TIME*1.65-wp.z*1.8+wp.y*3.0);
    ALBEDO=vec3(.18,.035,.15);
    EMISSION=vec3(.42,.035,.28)*(.32+.62*beat);
    ROUGHNESS=.42;
}
