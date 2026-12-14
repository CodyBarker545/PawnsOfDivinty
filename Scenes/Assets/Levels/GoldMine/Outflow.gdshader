shader_type spatial;
render_mode cull_disabled;
varying vec2 stream;
float center(float z) {return 0.43 * sin((z - 22.0) * 1.08);}
void vertex(){
    float z = VERTEX.z + 25.4;
    VERTEX.x = VERTEX.x * (0.81 + 0.12*sin(z*1.72)) + center(z);
    VERTEX.y -= max(0.0,z-28.5)*2.1;
    stream = vec2(UV.x,z);
}
void fragment(){
    float x = stream.x;
    float z = stream.y - TIME*0.70;
    float meander = sin(z*3.1+x*5.1+sin(z*2.0))*0.9;
    float crest = sin(z*28.0+meander+sin(x*15.0))*0.5+0.5;
    float rim = pow(abs(2.0*x-1.0),5.0);
    float ripple = smoothstep(0.86,1.0,crest)*(0.2+0.8*rim);
    ALBEDO = mix(vec3(0.037,0.107,0.111), vec3(0.22,0.34,0.31),rim*0.63+ripple*0.55);
    NORMAL = normalize(NORMAL + vec3(sin(z*25.0+x*9.0)*0.055,0.0,cos(z*19.0+x*12.0)*0.075));
    ROUGHNESS = 0.24+rim*0.14;
    METALLIC = 0.15;
}
