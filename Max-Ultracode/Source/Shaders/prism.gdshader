shader_type spatial;
render_mode diffuse_burley,specular_schlick_ggx;
uniform sampler2D flecks:filter_linear_mipmap,repeat_enable;
uniform sampler2D drops:filter_linear_mipmap,repeat_enable;
uniform vec4 lamps=vec4(0.);
#include "res://Shaders/rearpass.gdshaderinc"
global uniform vec4 km_motion;
global uniform vec4 km_weather;
global uniform vec4 km_lamps;
varying vec3 loc;

void vertex(){loc=VERTEX;}
void fragment(){
    int code=int(UV2.x+.5);
    bool red=code==1;
    bool amber=code==2;
    bool clear=code==3;
    bool side=code==4;
    bool passive=code==5;
    float rain=km_weather.w;
    vec2 pos=loc.xy+loc.zy*.653;
    vec3 n=texture(flecks,pos*5.45).rgb;
    vec3 water=texture(drops,pos*2.08).rgb;
    float dirt=smoothstep(.618,.723,n.r*.38+n.g*.48+n.b*.29);
    vec3 color=pow(COLOR.rgb,vec3(2.2));
    vec2 count=passive?vec2(45.,39.):side?vec2(18.,7.):clear?vec2(9.,10.):
        amber?vec2(14.,10.):red?vec2(24.,10.):vec2(56.,15.);
    vec2 grid=UV*count;
    vec2 footprint=fwidth(grid);
    float detail=1.-smoothstep(.38,1.128,max(footprint.x,footprint.y));
    if(passive)grid.x+=floor(grid.y)*.5;
    vec2 cell=fract(grid)-.5;
    float rho=passive?length(cell):max(abs(cell.x),abs(cell.y));
    float rib=1.-smoothstep(.389,.492,rho);
    vec2 tilt=cell*mix(1.,-.53,smoothstep(.31,.44,rho));
    vec3 u=normalize(abs(NORMAL.y)<.92?cross(NORMAL,vec3(.0,1.,.0)):cross(NORMAL,vec3(1.,.0,.0)));
    vec3 v=cross(u,NORMAL);
    vec2 bump=detail*tilt*(passive?1.13:.719)+rain*.807*(water.rg-.5);
    float spark=pow(max(.0,1.-distance(cell,vec2(.202,-.243))*3.211),2.)*detail;
    vec2 d=abs(UV-.5);
    float bands=abs(fract(UV.y*3.)-.5);
    float fm=max(.019,fwidth(UV.y)*1.5);
    float strip=(1.-smoothstep(.154-fm,.177+fm,bands))*(1.-smoothstep(.431,.48,d.x));
    strip=mix(strip,.263,smoothstep(.066,.276,fwidth(UV.y)));
    float diode=1.-smoothstep(.144,.352,length(vec2(cell.x,1.71*bands)));
    if(clear)strip=.331+.66*(1.-smoothstep(.18,.58,length(d)));
    if(side)strip=.52+.48*(1.-smoothstep(.164,.46,d.y));
    vec3 led=red?vec3(1.,.006,.002):clear?vec3(1.,.921,.756):vec3(1.,.29,.014);
    float bright=red?lamps.x:amber?(UV2.y<0.?lamps.y:lamps.z):
        clear?lamps.w:side?step(.067,km_lamps.w)*.591:.0;
    float light=bright*(.131+strip*1.862+2.873*diode*detail);
    float face=pow(clamp(dot(VIEW,NORMAL),.0,1.),13.);
    float reflectance=(.062+face*.19)*(passive?1.31:.596);
    ALBEDO=color*(.543+.186*n.r+detail*(rib-.811)*.573+strip*.272);
    ALBEDO=mix(ALBEDO,vec3(.23,.149,.097),dirt*.279);
    ROUGHNESS=.209+.261*dirt+.064*detail*(1.-rib)-water.b*rain*.093;
    METALLIC=.193;
    SPECULAR=.42;
    CLEARCOAT=.896-.336*dirt;
    CLEARCOAT_ROUGHNESS=.092+.198*dirt;
    vec3 shine=color*(reflectance+spark*.923)*(1.-.978*km_weather.z);
    EMISSION=(shine+led*light+vec3(.71,.408,.175)*spark*(.033+light*.149))*(1.-.327*dirt);
    if(passive||code==0||side){
        vec3 p=(INV_VIEW_MATRIX*vec4(VERTEX,1.)).xyz;
        float back=escort(p,mat3(INV_VIEW_MATRIX)*NORMAL,mat3(INV_VIEW_MATRIX)*VIEW);
        float power=back*(.181+max(km_weather.z,km_motion.z)*(passive?2.36:.661));
        EMISSION+=color*power*(1.-.428*dirt)*(1.+spark);
    }
    NORMAL=normalize(NORMAL+u*bump.x+v*bump.y);
}
