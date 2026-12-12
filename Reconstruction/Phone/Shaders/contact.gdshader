shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_mix;
void fragment(){float d=length((UV-vec2(0.5))*2.0);ALBEDO=vec3(0.07,0.06,0.045);ALPHA=(1.0-smoothstep(0.1,0.99,d))*0.48;}
