shader_type spatial;
uniform vec4 tint : source_color = vec4(0.42,0.40,0.36,1.0);
uniform float quality = 1.0;
varying vec3 wpos;
varying vec3 world_normal;
float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
void vertex(){wpos=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;world_normal=MODEL_NORMAL_MATRIX*NORMAL;}
void fragment(){
 vec3 n=abs(normalize(world_normal));
 vec2 uv=n.y>0.7?wpos.xz:(n.x>n.z?wpos.zy:wpos.xy);
 uv/=vec2(0.92,0.46);uv.x+=0.5*mod(floor(uv.y),2.0);
 vec2 f=fract(uv);vec2 cell=floor(uv);
 float edge=min(min(f.x,1.0-f.x),min(f.y,1.0-f.y));
 float seam=smoothstep(0.019,0.053,edge);
 float grit=hash(floor(uv*63.0));
 vec3 block=tint.rgb*(0.78+0.37*hash(cell));
 float fade=1.0-smoothstep(12.0,75.0,length(VERTEX));
 block*=1.0+(grit-0.5)*0.18*quality*fade;
 ALBEDO=mix(tint.rgb*0.48,block,seam);ROUGHNESS=0.94;SPECULAR=0.22;
}
