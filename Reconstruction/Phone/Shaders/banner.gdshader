shader_type spatial;
render_mode cull_disabled;
uniform vec4 cloth : source_color = vec4(0.15,0.24,0.46,1.0);
uniform float wind=0.65;
void vertex(){float free_end=UV.y;VERTEX.z+=sin(VERTEX.x*4.0+VERTEX.y*2.0-TIME*3.0)*0.14*free_end*wind;}
void fragment(){float trim=1.0-step(0.045,min(min(UV.x,1.0-UV.x),1.0-UV.y));vec2 p=(UV-vec2(0.5,0.42))*vec2(1.0,1.8);float crest=1.0-smoothstep(0.225,0.245,abs(p.x)+abs(p.y));ALBEDO=mix(cloth.rgb,vec3(0.72,0.53,0.26),max(trim,crest));ROUGHNESS=0.88;}
