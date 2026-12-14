shader_type spatial;
varying vec3 wp;
uniform sampler2D floor_color:source_color,filter_linear_mipmap,repeat_enable;
uniform sampler2D floor_normal:hint_normal,filter_linear_mipmap,repeat_enable;
void vertex(){wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
void fragment(){
    vec2 q=(wp.xz-vec2(16.,19.88))/vec2(1.57,1.23);
    float a=atan(q.y,q.x);
    if(length(q)<1.03*(1.+.085*sin(3.*a+.45)+.07*sin(5.*a-.25)))discard;
    ALBEDO=texture(floor_color,UV).rgb;
    NORMAL_MAP=texture(floor_normal,UV).rgb;
    NORMAL_MAP_DEPTH=.16;ROUGHNESS=.94;
}
