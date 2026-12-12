shader_type spatial;
render_mode unshaded,cull_disabled,depth_draw_never;
uniform vec4 shade : source_color;
void fragment(){
 float r=length((UV-.5)*2.);
 ALBEDO=shade.rgb;
 ALPHA=(1.-smoothstep(.04,.98,r))*.57;
}
