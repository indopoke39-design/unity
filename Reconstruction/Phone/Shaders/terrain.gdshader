shader_type spatial;
render_mode cull_disabled, diffuse_burley;
uniform float quality=1.0;
uniform float wetness=0.0;
uniform float region=0.0;
uniform sampler2D earth : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D mineral : filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 wp;
varying vec3 ground_color;
void vertex(){
 wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
 ground_color=OUTPUT_IS_SRGB?COLOR.rgb:pow(COLOR.rgb,vec3(2.2));
}
void fragment(){
 vec2 p=wp.xz;
 vec4 local=texture(earth,p*.52);
 vec4 patch=texture(mineral,mat2(vec2(.65,.76),vec2(-.76,.65))*p*.084);
 vec4 macro=texture(earth,p*.0257);
 float rough=local.a;
 float fade=1.0-smoothstep(13.0,30.0+quality*45.0,length(VERTEX));
 float road=abs(p.x+1.44*sin(p.y*.063)+.61*sin(p.y*.173)+.37*(patch.b-.5));
 float worn=1.-smoothstep(1.1,3.6,road+macro.b*.71);
 float rut=(1.-smoothstep(.1,.41,abs(road-.816)))*worn;
 float wash=region<.5?smoothstep(11.,14.,abs(p.x))*(1.-smoothstep(2.62,5.2,abs(p.y)+.58*patch.b)):0.;
 float stony=smoothstep(.53,.85,patch.b+macro.b*.37-.22);
 vec3 soil=region<.5?vec3(.495,.379,.245):vec3(.447,.338,.237);
 if(!OUTPUT_IS_SRGB)soil=pow(soil,vec3(2.2));
 vec3 color=mix(ground_color,soil,clamp(stony*.42+worn*.78+wash,0.,1.));
 float value=.96+.65*(local.b-.64)+.47*(patch.b-.63)+.52*(macro.b-.63);
 float water=clamp(wetness*.67+wash+rut*.35,0.,1.);
 ALBEDO=color*value*(1.-.11*rut-.27*water);
 vec2 slope=(local.rg-.5)*fade*.79+(patch.rg-.5)*.21;
 NORMAL=normalize(NORMAL+mat3(VIEW_MATRIX)*vec3(slope.x,0.,slope.y));
 ROUGHNESS=mix(rough,.32,water*.83);SPECULAR=.26+.14*water;
}
