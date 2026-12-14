shader_type spatial;
render_mode cull_disabled;
varying vec3 p;
varying vec3 n;
uniform sampler2D relief : repeat_enable, filter_linear_mipmap;
uniform float lustre = 0.04;
uniform float grain = 0.63;
void vertex(){
    p=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;
    n=normalize(MODEL_NORMAL_MATRIX*NORMAL);
}
void fragment(){
    vec3 weights=pow(abs(n),vec3(4.0)); weights/=max(dot(weights,vec3(1.0)),0.001);
    float grit=dot(vec3(texture(relief,p.yz*.79).r,texture(relief,p.xz*.79).r,texture(relief,p.xy*.79).r),weights);
    float veins=sin(p.y*31.0+p.x*2.1+2.6*sin(p.z*1.6+p.y*.65));
    float shade=.90+grain*(grit-.45)+.035*veins;
    ALBEDO=COLOR.rgb*shade;
    ROUGHNESS=clamp(.89-lustre*.52+(grit-.5)*.13,.27,1.0);
    METALLIC=lustre;
    vec3 dp1=dFdx(VERTEX), dp2=dFdy(VERTEX);
    vec3 t1=cross(dp2,NORMAL),t2=cross(NORMAL,dp1);
    float det=dot(dp1,t1);
    vec3 grad=(dFdx(grit)*t1+dFdy(grit)*t2)/max(abs(det),0.000001)*sign(det);
    NORMAL=normalize(NORMAL-clamp(grad,vec3(-5.),vec3(5.))*.007);
}
