shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_disabled;
uniform sampler2D joints : filter_nearest, repeat_disable;
varying vec3 dye;
void vertex(){
 int row=int(round(INSTANCE_CUSTOM.r*255.0))+256*int(round(INSTANCE_CUSTOM.g*255.0));
 int j=3*int(round(UV2.x));
 vec4 a=texelFetch(joints,ivec2(j,row),0);
 vec4 b=texelFetch(joints,ivec2(j+1,row),0);
 vec4 c=texelFetch(joints,ivec2(j+2,row),0);
 mat3 bone=transpose(mat3(a.xyz,b.xyz,c.xyz));
 vec4 data=texelFetch(joints,ivec2(99,row),0);
 if(j==48)VERTEX.z+=data.a*.1255*VERTEX.y*VERTEX.y;
 VERTEX=bone*VERTEX+vec3(a.w,b.w,c.w);
 NORMAL=normalize(bone*NORMAL);
 float kind=round(UV2.y);
 vec3 color=kind==2.?data.rgb:COLOR.rgb;
 if(kind==8.)color*=mix(.48,1.24,INSTANCE_CUSTOM.b);
 if(kind<1.5)color*=.84;
 dye=OUTPUT_IS_SRGB?color:pow(color,vec3(2.2));
}
void fragment(){ALBEDO=dye;ROUGHNESS=.82;}
