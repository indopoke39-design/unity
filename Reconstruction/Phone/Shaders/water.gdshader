shader_type spatial;
render_mode cull_disabled;
uniform vec4 water_color : source_color = vec4(0.21,0.37,0.39,1.0);
varying vec3 wpos;
void vertex(){wpos=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;}
void fragment(){
 vec2 p=wpos.xz;float rip=sin(p.x*2.1+p.y*3.1+TIME*1.45)*sin(p.y*5.6-p.x*0.65-TIME*1.8);
 float glint=pow(max(0.0,rip),12.0);
 ALBEDO=water_color.rgb*(0.88+0.12*rip)+vec3(0.12,0.14,0.12)*glint;ROUGHNESS=0.28+0.12*rip;METALLIC=0.12;SPECULAR=0.7;
}
