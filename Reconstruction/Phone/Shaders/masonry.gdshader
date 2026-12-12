shader_type spatial;
render_mode cull_disabled;
uniform vec4 tint : source_color = vec4(.42,.4,.36,1.);
uniform sampler2D relief : filter_linear_mipmap_anisotropic,repeat_enable;
uniform float quality=1.;
uniform float surface=0.;
uniform float wetness=0.;
varying vec3 p;
varying vec3 normal_ws;
void vertex(){p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;normal_ws=normalize(MODEL_NORMAL_MATRIX*NORMAL);}
float rand2(vec2 s){return fract(52.982*fract(dot(s,vec2(.06711,.005837))));}
void fragment(){
 vec3 n=abs(normal_ws);
 vec2 uv=n.y>.72?p.xz:n.x>n.z?p.zy:p.xy;
 vec4 tex=texture(relief,uv*vec2(.56,.72));
 vec4 large=texture(relief,uv*.163);
 float fade=1.-smoothstep(13.,42.+quality*20.,length(VERTEX));
 float value=.91+(tex.b-.62)*.72+(large.b-.6)*.57;
 vec2 grad=(tex.rg-.5)*fade*.75;
 if(surface<.5){
  vec2 uvw=uv+vec2(tex.b-.57,large.b-.6)*.047;
  float course=floor(uvw.y/.368);
  vec2 q=vec2(uvw.x/(.58+.36*rand2(vec2(course,1.)))+rand2(vec2(course,4.)),uvw.y/.368);
  vec2 d=(fract(q)-.5)*vec2(.76,.368);
  vec2 edge=vec2(.38,.184)-abs(d);
  float dist=min(edge.x,edge.y);
  float width=max(.006,min(.04,length(fwidth(uv))*.56));
  float lip=smoothstep(0.,.022,dist);
  float mortar=smoothstep(.01-width,.01+width,dist);
  value*=mix(.51,.78+rand2(floor(q))*.34,mortar);
  grad+=(edge.x<edge.y?vec2(sign(d.x),0.):vec2(0.,sign(d.y)))*lip*(1.-lip)*1.31*fade;
 }else if(surface<1.5){
  float bedding=sin((p.y+.115*sin(p.x*1.12)+large.b*.25)*17.);
  value*=.95+.085*bedding;
 }else{value*=.94+.1*sin(uv.y*37.+large.b*6.);}
 vec3 pert=n.y>.72?vec3(grad.x,0.,grad.y):n.x>n.z?vec3(0.,grad.y,grad.x):vec3(grad,0.);
 NORMAL=normalize(NORMAL+mat3(VIEW_MATRIX)*pert);
 ALBEDO=tint.rgb*value*(1.-.19*wetness)*mix(.65,1.,smoothstep(0.,.76,p.y));
 ROUGHNESS=tex.a-.18*wetness;SPECULAR=.23;
}
