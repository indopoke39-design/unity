shader_type spatial;
render_mode cull_disabled;
uniform vec4 cloth : source_color = vec4(.15,.24,.46,1.);
uniform float wind=.65;
void vertex(){
 float phase=MODEL_MATRIX[3].x*.43+TIME*2.;
 float curl=sin(14.*UV.x+UV.y*4.-phase)*.047+sin(6.*UV.y-phase)*.103;
 VERTEX.z+=curl*wind*UV.y;
 VERTEX.y-=UV.y*.061*abs(sin(UV.x*6.28));
 NORMAL.x+=cos(UV.x*14.+4.*UV.y-phase)*.24*UV.y;
 NORMAL=normalize(NORMAL);
}
void fragment(){
 vec2 p=(UV-vec2(.5,.42))*vec2(1.,1.8);
 float d=abs(p.x)+abs(p.y);
 float edge=min(min(UV.x,1.-UV.x),1.-UV.y);
 float hem=1.-smoothstep(.016,.021,edge);
 float band=1.-smoothstep(.004,.009,abs(edge-.047));
 float crest=max(1.-smoothstep(.014,.023,abs(d-.244)),1.-smoothstep(.105,.114,d));
 float crossbar=1.-smoothstep(.016,.023,min(abs(p.x),abs(p.y)));
 crest=max(crest,crossbar*(1.-smoothstep(.28,.3,d)));
 ALBEDO=mix(cloth.rgb,vec3(.771,.574,.275),max(max(hem,band),crest))*(.81+.19*sin(UV.x*3.14));
 ROUGHNESS=.82;
}
