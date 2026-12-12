shader_type spatial;
render_mode cull_disabled, diffuse_burley;
uniform sampler2D joints : filter_nearest,repeat_disable;
uniform sampler2D alloy : filter_linear_mipmap,repeat_enable;
uniform sampler2D fabric : filter_linear_mipmap,repeat_enable;
uniform sampler2D links : filter_linear_mipmap,repeat_enable;
uniform sampler2D leather : filter_linear_mipmap,repeat_enable;
uniform sampler2D timber : filter_linear_mipmap,repeat_enable;
uniform float wetness=0.0;
uniform float quality=1.0;
varying flat float kind;
varying vec3 pigment;
void vertex(){
 int row=int(round(INSTANCE_CUSTOM.r*255.0))+256*int(round(INSTANCE_CUSTOM.g*255.0));
 int j=3*int(round(UV2.x));
 vec4 a=texelFetch(joints,ivec2(j,row),0);
 vec4 b=texelFetch(joints,ivec2(j+1,row),0);
 vec4 c=texelFetch(joints,ivec2(j+2,row),0);
 mat3 bone=transpose(mat3(a.xyz,b.xyz,c.xyz));
 vec4 uniform_data=texelFetch(joints,ivec2(99,row),0);
 bool fp=uniform_data.a<-.5;
 if(j==48)VERTEX.z+=(uniform_data.a+(fp?2.:0.))*.084*pow(abs(VERTEX.y)/.818,2.);
 VERTEX=bone*VERTEX+vec3(a.w,b.w,c.w);
 NORMAL=normalize(bone*NORMAL);
 kind=round(UV2.y);
 if(fp&&((j<48&&j!=12&&j!=15&&j!=21&&j!=24)||j==96))VERTEX=vec3(0.);
 vec3 tint=uniform_data.rgb;
 vec3 dye=kind==2.0?tint:COLOR.rgb;
 if(j<45){
  vec4 kit=texelFetch(joints,ivec2(100,row),0);
  float tier=j==6?kit.x:j==15||j==24?kit.z:j>=27?kit.w:kit.y;
  if(tier<.5&&kind<1.5){kind=5.;dye=vec3(.34,.218,.16);}
  if(tier>1.5&&kind==5.){kind=0.;dye=vec3(.382,.42,.46);}
  if(tier>1.5&&kind==0.)dye*=vec3(1.13,1.04,.91);
 }
 if(kind==8.0)dye*=mix(0.48,1.24,INSTANCE_CUSTOM.b);
 if(kind==7.0 && dye.r>dye.g*1.18)dye*=0.79+0.33*INSTANCE_CUSTOM.a;
 pigment=OUTPUT_IS_SRGB?dye:pow(dye,vec3(2.2));
}
void fragment(){
 bool metallic=kind<1.5||kind==4.0;
 float near_field=(1.0-smoothstep(5.0,14.0+quality*15.0,length(VERTEX)));
 vec4 detail=vec4(.5,.5,.675,metallic?.45:.76);
 vec2 tex=UV;
 vec3 dp=dFdx(VERTEX),dq=dFdy(VERTEX);
 vec2 du=dFdx(tex),dv=dFdy(tex);
 if(near_field>0.01){
  if(kind<1.5)detail=textureGrad(alloy,tex,du,dv);
  else if(kind<3.5)detail=textureGrad(fabric,tex,du,dv);
  else if(kind<4.5)detail=textureGrad(links,tex,du,dv);
  else if(kind==6.0)detail=textureGrad(timber,tex,du,dv);
  else detail=textureGrad(leather,tex,du,dv);
 }
 vec3 n=NORMAL;
 vec3 t=cross(dq,n)*du.x+cross(n,dp)*dv.x;
 vec3 b=cross(dq,n)*du.y+cross(n,dp)*dv.y;
 float scale=inversesqrt(max(1e-14,max(dot(t,t),dot(b,b))));
 float fac=near_field*(kind==7.0?.18:.54);
 NORMAL=normalize(n+((detail.r-.5)*t+(detail.g-.5)*b)*scale*fac);
 float moisture=wetness*mix(.23,1.0,clamp(NORMAL.y+.5,0.0,1.0));
 ALBEDO=pigment*(1.0+(detail.b-.67)*near_field*(kind==7.0?.32:1.02))*(1.0-.13*moisture);
 ROUGHNESS=clamp(mix(metallic?.48:.79,detail.a,near_field)-.14*moisture,.24,.94);
 METALLIC=metallic?(kind==4.0?.53:.68):0.0;
 SPECULAR=kind==7.0?.26:.42;
}
