shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_disabled;
#include "res://Shaders/coastlight.gdshaderinc"
uniform sampler2D terraces:hint_default_black,repeat_disable,filter_linear_mipmap;
uniform sampler2D kyfield:repeat_disable,filter_linear_mipmap_anisotropic;
uniform sampler2D kycover:repeat_disable,filter_linear_mipmap_anisotropic;
uniform sampler2D pegmatite:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D lichen:source_color,repeat_enable,filter_linear_mipmap;
uniform sampler2D quartz:source_color,repeat_enable,filter_linear_mipmap;
uniform sampler2D granite:source_color,repeat_enable,filter_linear_mipmap;
uniform sampler2D strata:source_color,repeat_enable,filter_linear_mipmap_anisotropic;
uniform sampler2D scree:source_color,repeat_enable,filter_linear_mipmap;
uniform sampler2D noise:repeat_enable,filter_linear_mipmap;
varying vec3 world;
varying vec2 tile;
void vertex(){
    world=VERTEX;
    tile=cliffUV(world);
}
void fragment(){
    if(CAMERA_POSITION_WORLD.y<-.12 && world.y<.03){discard;}
    vec3 f=texture(kyfield,tile).rgb;
    vec3 s=texture(kycover,tile).rgb;
    vec2 xz=2.*f.rg-1.;
    vec3 face=normalize(vec3(xz.x,sqrt(max(.002,1.-dot(xz,xz))),xz.y));
    vec2 wide=world.xz*.00083+world.y*vec2(.00023,.00037);
    float front=dot(world.xz,vec2(-.851,.525));
    float inland=dot(world.xz,vec2(-.525,-.851));
    vec2 cliff=vec2(front+.285*world.y+.256*inland,-world.y+.057*front-.106*inland);
    vec3 broad=texture(noise,wide).rgb;
    vec3 fine=texture(noise,cliff/117.).rgb;
    float swell=texture(noise,cliff/713.).r;
    float strataScale=.83+.24*swell;
    // Near-vertical rock outcrops need a second projection independent of the
    // horizontal survey. Rotate the granite seams between the two headlands.
    vec2 gully=vec2(front*.89+.70*inland-.127*world.y,world.y+.13*front);
    vec2 dip=vec2(front+.26*inland-.17*world.y,-world.y+.07*front);
    vec2 tract=vec2(front-.66*inland+.32*world.y,-world.y+.14*front);
    vec3 gneiss=texture(pegmatite,dip/vec2(288.,188.)+broad.gb*.034).rgb;
    vec3 lower=texture(pegmatite,tract/vec2(-136.,93.)+broad.bg*.072).rgb;
    vec3 ribs=mix(gneiss,lower,smoothstep(.33,.76,swell*.73+.37*fine.r));
    float tilt=(1.-smoothstep(.15,.72,face.y));
    float fissure=.21*swell+.54*fine.g+.25*fine.b;
    vec2 twist=texture(noise,gully/39.).gb-.5;
    vec3 mineralNormal=vec3(twist.x*.74,twist.y,(fissure-.5)*.51);
    float cliffRock=max(tilt,.47*s.g)*smoothstep(.27,.76,s.g);
    vec2 facets=(cliff+vec2(10.,-7.)*swell+vec2(2.4,-1.7)*fine.r);
    vec3 rock=texture(strata,facets/vec2(151.,109.)).rgb;
    vec3 stone=texture(granite,facets*.0042).rgb;
    vec3 schist=texture(quartz,cliff*.039).rgb;
    vec3 moss=texture(lichen,world.xz/39.).rgb;
    vec3 flint=mix(stone,rock,smoothstep(.18,.81,broad.r*.68+.51*swell));
    flint=mix(flint,schist,.21);
    float luma=dot(ribs,vec3(.23,.52,.25));
    vec3 exposed=ribs*vec3(.93,.95,.94)*(.71+.51*fine.b);
    flint=mix(flint,exposed*(.89+.31*stone),cliffRock*.95);
    flint*=vec3(.65,.68,.71)*(.57+.6*s.r+.73*s.b+.16*fine.b)*strataScale;
    flint*=mix(1.,.73+1.37*luma+.52*(fine.g-.57),cliffRock);
    vec3 broken=normalize(mat3(INV_VIEW_MATRIX)*cross(dFdx(VERTEX),dFdy(VERTEX)));
    if(dot(broken,face)<0.)broken=-broken;
    face=normalize(mix(face,broken,.29*cliffRock)+mineralNormal*(.19+1.48*cliffRock));
    flint=mix(flint,moss,.36*smoothstep(.21,.76,broad.g)*(1.-s.r));
    vec3 osier=texture(scree,world.xz*.0086).rgb;
    float pasture=clamp(.64*swell+.64*broad.g+.16*fine.r,0.,1.);
    vec3 meadow=mix(vec3(.057,.075,.026),vec3(.255,.292,.068),pasture)*(.55+.56*fine.r);
    meadow=meadow*(.73+1.01*osier)+.061*osier;
    meadow=mix(meadow,moss*.49,smoothstep(.45,.88,s.g+.7*broad.r-.36));
    float edge=s.g+.31*(broad.g-.52)+.23*(fine.g-.57);
    vec3 grass=mix(meadow,flint,smoothstep(.12,.79,edge));
    vec3 woods=mix(vec3(.012,.024,.021),vec3(.057,.096,.041),s.b+.136*broad.b);
    woods*=.65+.36*fine.r+.35*broad.r;
    vec3 albedo=mix(grass,woods,smoothstep(.02,.85,s.r+.04*(fine.g-.61)));
    float garden=texture(terraces,tile).r;
    vec3 clearing=mix(grass,meadow*(.81+.28*broad.b),.42);
    albedo=mix(albedo,clearing,smoothstep(.03,.81,garden+.03*(fine.g-.57)));
    float ridge=world.y+175.*(broad.r-.52)+99.*(swell-.47)+46.*(fine.r-.5);
    float snow=clamp(.93*smoothstep(693.,798.,ridge)+.81*km_weather.y,0.,1.);
    snow*=smoothstep(.20,.86,face.y+.32*fine.b+.09*s.b-.21);
    albedo=mix(albedo,vec3(.61,.664,.711)*(.8+.41*fine.g),snow);
    float shade=lightMask(tile);
    float patch=texture(noise,vec2(front*.00052+km_motion.x*.00081,inland*.00093)+.072*world.y*.001).r;
    float cloud=mix(.47,1.14,smoothstep(.422,.59,patch+.033*broad.g));
    float ao=clamp(.39+1.09*f.b,.26,1.);
    albedo*=mix(.38,1.,smoothstep(-.06,5.1,world.y))*(1.-.39*km_weather.x);
    ALBEDO=max(vec3(.002),albedo)*ao*cloud;
    BACKLIGHT=grass*.148*(1.-s.r);
    EMISSION=vec3(.018,.021,.005)*km_sun.w*cloud*smoothstep(.54,.91,pasture)*(1.-s.r)*(1.-s.g)*smoothstep(4.,44.,world.y);
    if(coastal_bounds.z<2000.){
        // Diffuse sky and water fill in the shaded lower walls of the inlet.
        float bounce=1.-smoothstep(24.,415.,world.y);
        float sky=km_sun.w*(1.-s.r);
        EMISSION+=sky*(.0063+.013*bounce)*(.22+2.56*flint)*vec3(.85,.96,1.);
        shade=.21+.79*shade;
    }
    float low=(1.-smoothstep(19.,163.,world.y))*(1.-km_weather.z*.965);
    float diffuse=.16*garden+.073*shade+.071*low;
    EMISSION+=low*diffuse*albedo*(1.-.27*km_weather.w)+.018*low*(1.-s.r)*flint;
    AO=.27+.73*max(shade,.61*garden);
    AO_LIGHT_AFFECT=1.;
    NORMAL=normalize(mat3(VIEW_MATRIX)*face);
    ROUGHNESS=.93;
}
