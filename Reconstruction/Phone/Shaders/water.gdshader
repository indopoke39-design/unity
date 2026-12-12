shader_type spatial;
render_mode cull_disabled, diffuse_burley;
uniform sampler2D flow : filter_linear_mipmap_anisotropic,repeat_enable;
uniform vec4 sky_tint : source_color =vec4(.68,.78,.82,1.);
uniform float storm=0.;
varying vec3 wp;
void vertex(){
 wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
 VERTEX.y+=.011*sin(wp.x*2.+TIME*1.95)*cos(wp.z*1.5+.79*TIME);
}
void fragment(){
 vec2 p=wp.xz;
 vec4 a=texture(flow,p*vec2(.31,.68)+vec2(-.17,.019)*TIME);
 vec4 b=texture(flow,p.yx*.435+vec2(-.028,.123)*TIME);
 vec2 db=(a.xy+b.yx-1.)*(.36+storm*.28);
 NORMAL=normalize(NORMAL+mat3(VIEW_MATRIX)*vec3(db.x,0.,db.y));
 float fresnel=.045+.85*pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),4.);
 float shore=smoothstep(2.05,3.17,abs(p.y)+.29*(b.b-.5));
 vec3 bank=mix(vec3(.076,.215,.226),vec3(.31,.291,.197),shore);
 ALBEDO=mix(OUTPUT_IS_SRGB?bank:pow(bank,vec3(2.2)),sky_tint.rgb*.61,fresnel);
 SPECULAR=.31;ROUGHNESS=.173+storm*.18+shore*.16;
}
