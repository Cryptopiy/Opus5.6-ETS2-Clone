# Copies CC0 maps into the project and writes import settings (mipmaps, VRAM compression, normal flag)
import cv2,numpy as np,os,shutil,glob,sys
A='work/claude/assets/'; O='game/surf/'; os.makedirs(O,exist_ok=True)
rd=lambda p:cv2.imdecode(np.fromfile(p,'u1'),1)
IMP='[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n\n[deps]\n\nsource_file="res://%s"\n\n[params]\n\ncompress/mode=%d\ncompress/high_quality=%s\ncompress/lossy_quality=0.7\ncompress/hdr_compression=1\ncompress/normal_map=%d\ncompress/channel_pack=0\nmipmaps/generate=true\nmipmaps/limit=-1\nroughness/mode=0\nroughness/src_normal=""\nprocess/fix_alpha_border=true\nprocess/premult_alpha=false\nprocess/normal_map_invert_y=false\nprocess/hdr_as_srgb=false\nprocess/hdr_clamp_exposure=false\nprocess/size_limit=0\ndetect_3d/compress_to=0\n'
def imp(p,nor=0,mode=2,hq='false'):
    rel=p.split('game/')[1]
    if not os.path.exists(p+'.import'): open(p+'.import','w',newline='\n').write(IMP%(rel,mode,hq,nor))
names={'worn_asphalt':2048,'asphalt_02':2048,'leafy_grass':2048,'forrest_ground_01':2048,'gravel_road':1024,'marble_cliff_03':2048,'rock_wall_10':1024,'concrete_wall_008':2048,'brick_wall_006':2048,'red_brick':2048,'roof_slates_02':2048,'clay_roof_tiles_02':2048,'corrugated_iron_02':1024,'box_profile_metal_sheet':1024,'white_plaster_02':1024,'stone_wall_04':2048,'concrete_pavers':1024,'concrete_floor_worn_001':2048,'rust_coarse_01':1024,'weathered_planks':1024,'fabric_leather_01':1024,'pine_bark':1024,'snow_02':1024,'aerial_grass_rock':2048,'rocky_terrain_02':2048}
for n,s in names.items():
    for k in ['diff','nor','arm']:
        o=O+f'{n}_{k}.jpg'
        if not os.path.exists(o):
            m=rd(A+f'tex/{n}_{k}.jpg')
            if n=='concrete_wall_008' and k=='diff': g=m.mean(2,keepdims=True); m=(g*.88+m*.12).astype('u1')
            cv2.imwrite(o,cv2.resize(m,(s,s),interpolation=cv2.INTER_AREA) if m.shape[0]!=s else m,[1,93])
        imp(o,1 if k=='nor' else 0)
mods={'namaqualand_cliff_01':'drone_rock_01','namaqualand_cliff_02':'drone_rock_02','mountainside':'mountainside','rock_face_01':'rock_face_01','rock_face_02':'rock_face_02','boulder_01':'boulder_01','rock_moss_set_01':'rock_moss','concrete_road_barrier':'barrier'}
for d,n in mods.items():
    for k in ['diff','nor_gl']:
        f=[x for x in glob.glob(A+f'mod/{d}/textures/*') if k in x][0]; o=f'game/nature/{n}_{"n" if k!="diff" else "c"}.jpg'
        cv2.imwrite(o,rd(f),[1,92]); imp(o,int(k!='diff'))
for d in ['fern_02','shrub_02','shrub_04','grass_medium_02','nettle_plant','dandelion_01']:
    fs=[os.path.basename(x) for x in glob.glob(A+f'mod/{d}/textures/*')]
    o=f'game/nature/{d}_c.jpg'; cv2.imwrite(o,rd([x for x in glob.glob(A+f'mod/{d}/textures/*') if 'diff' in x][0]),[1,92]); imp(o)
    print(d,fs)
for f in glob.glob('game/nature/*.png'): imp(f,1 if (f.endswith('_n.png') and 'imp_' not in f and 'massif' not in f) else 0)
for f in ['kloofendal_48d_partly_cloudy_puresky','overcast_soil_puresky','kloppenheim_06_puresky','qwantani_puresky']:
    a=cv2.imdecode(np.fromfile(A+f'sky/{f}.hdr','u1'),-1); l=a.max(2); i=np.unravel_index(np.argmax(cv2.GaussianBlur(np.minimum(l,2000),(0,0),4)),l.shape); print(f,a.shape,'sun u %.4f elev %.1f'%(i[1]/a.shape[1],90-180*i[0]/a.shape[0]),'max',l.max(),'mean',a.mean(),'zenith',a[:200].mean((0,1)),'horizon',a[960:1020].mean((0,1)))
    shutil.copy(A+f'sky/{f}.hdr','game/surf/'+f+'.hdr')
