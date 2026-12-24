shader_type canvas_item;
render_mode unshaded;
uniform sampler2D chart : repeat_disable,filter_linear_mipmap;
uniform sampler2D elevation : repeat_disable,filter_linear;
uniform vec3 eye;
uniform vec2 aim;
uniform vec4 projection;
uniform float night=0.;
varying vec2 pane;
varying vec2 grid;
varying float range_m;
varying float level;
varying float sky;
void vertex(){
    float z=min(4250.,UV.y);
    vec2 pos=eye.xz+aim*z+vec2(-aim.y,aim.x)*UV.x;
    grid=pos/12288.+.5;
    float inside=1.-smoothstep(.483,.515,max(abs(grid.x-.5),abs(grid.y-.5)));
    level=textureLod(elevation,grid,0.).x*inside;
    float land=level-eye.y;
    // Compress high slopes, but retain the relief of small fields by the road.
    float diff=land/(1.+abs(land)*.00115);
    float p=1./(1.+projection.z*z);
    pane=vec2(350.+UV.x*projection.x*p,projection.w-(z*projection.y+diff*1.04)*p);
    pane.y=mix(pane.y,max(415.,pane.y),1.-smoothstep(-137.,-56.,z));
    range_m=z;
    sky=step(6000.,UV.y);
    if(sky>.5)pane.y=-90.;
    VERTEX=pane;
}
void fragment(){
    vec3 hill=texture(chart,grid).rgb;
    if(min(min(pane.x,pane.y),min(700.-pane.x,400.-pane.y))<0.) discard;
    vec3 daylight=pow(hill,vec3(1.197,1.139,1.107))*vec3(1.014,1.036,.976);
    float y=dot(hill,vec3(.2126,.7152,.0722));
    float high=smoothstep(.72,.86,hill.r)*smoothstep(.127,.39,hill.r-hill.b);
    float water=smoothstep(.034,.256,hill.b-hill.r);
    float contour=smoothstep(.935,.999,fract(level*.05))*min(1.,.51/(.02+fwidth(level)*.5));
    float depth=clamp(sqrt(max(0.,range_m-180.)*.000249),0.,1.);
    vec3 nocturne=vec3(.079,.154,.211)*(.459+1.69*y)+vec3(.009,.051,.097)*water;
    nocturne+=vec3(.94,.478,.104)*high*1.57+vec3(.053,.081,.099)*contour;
    vec3 plate=mix(daylight,nocturne,night);
    vec3 haze=mix(vec3(.673,.753,.815),vec3(.089,.146,.213),night);
    vec3 strip=mix(vec3(.29,.531,.755),vec3(.026,.066,.108),night);
    vec3 air=mix(strip,haze,smoothstep(.0,86.,pane.y));
    plate=mix(plate,haze,depth*.648);
    COLOR=vec4(mix(plate,air,smoothstep(0.,.068,sky)),1.);
}
