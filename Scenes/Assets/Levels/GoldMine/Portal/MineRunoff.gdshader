shader_type spatial;
render_mode cull_disabled;
varying vec2 stream;
void vertex() {
    float z = VERTEX.z + 25.4;
    VERTEX.x = VERTEX.x * (0.81 + 0.12*sin(z*1.72)) + 0.43*sin((z-22.0)*1.08);
    VERTEX.y -= max(0.0,z-28.5)*2.1;
    stream = vec2(UV.x,z);
}
void fragment() {
    float t=stream.y-TIME*0.44;
    float x=stream.x;
    float phase=sin(t*5.7+x*10.0)+0.55*sin(t*13.4-x*6.9);
    float streak=sin(t*24.0+x*9.3+phase*2.8)*0.5+0.5;
    float rim=pow(abs(x*2.0-1.0),3.0);
    ALBEDO=mix(vec3(0.052,0.112,0.111),vec3(0.18,0.215,0.18),rim*0.70)+vec3(0.028,0.033,0.031)*streak;
    NORMAL=normalize(NORMAL+vec3(.037*sin(t*19.0+x*9.0),0.0,.05*cos(t*21.0+x*14.0+phase)));
    ROUGHNESS=.31+rim*.17;
    ALPHA=1.0-smoothstep(0.74,1.0,abs(2.0*x-1.0));
}
