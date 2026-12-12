shader_type spatial;
render_mode cull_disabled;
uniform vec4 grass_color : source_color = vec4(0.31,0.37,0.16,1.0);
uniform float wind = 0.65;
varying float blade_height;
void vertex(){
 vec3 p=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;
 blade_height=clamp(VERTEX.y,0.0,1.0);
 float gust=sin(TIME*2.1+p.x*0.37+p.z*0.24)+0.4*sin(TIME*3.6+p.z*1.2);
 VERTEX.x+=gust*wind*blade_height*blade_height*0.22;
 VERTEX.z+=sin(TIME*1.4+p.x*0.49)*wind*blade_height*0.10;
}
void fragment(){ALBEDO=grass_color.rgb*mix(0.57,1.23,blade_height);ROUGHNESS=0.95;SPECULAR=0.16;}
