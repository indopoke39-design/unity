shader_type spatial;
render_mode cull_disabled, diffuse_burley;
uniform float quality = 1.0;
uniform float wetness = 0.0;
uniform float haze = 0.003;
uniform vec4 horizon : source_color = vec4(0.55,0.62,0.67,1.0);
varying vec3 ground_pos;
varying vec4 ground_color;
float hash(vec2 p) { return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453); }
float noise2(vec2 p) { vec2 i=floor(p); vec2 f=fract(p); f=f*f*(3.0-2.0*f); return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y); }
void vertex(){ ground_pos=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz; ground_color=COLOR; }
void fragment(){
 vec2 p=ground_pos.xz;
 float broad=noise2(p*0.19); float grain=noise2(p*3.8);
 float fade=1.0-smoothstep(18.0,65.0,length(VERTEX));
 float detail=quality*fade;
 float pebble=noise2(p*22.0);
 float grit=(grain-0.5)*0.18+(pebble-0.5)*0.15*detail;
 float soil=smoothstep(0.44,0.74,broad);
 vec3 base=ground_color.rgb*mix(vec3(0.78,0.85,0.73),vec3(1.11,1.04,0.88),soil);
 base*=1.0+grit;
 base=mix(base,base*0.68,wetness*0.55);
 float fog=1.0-exp(-length(VERTEX)*haze);
 ALBEDO=mix(base,horizon.rgb,clamp(fog,0.0,0.91));
 ROUGHNESS=mix(0.95,0.5,wetness); SPECULAR=0.22+wetness*0.19;
}
