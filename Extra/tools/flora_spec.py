"""Общие сведения о растительности для tools/leaves.py, trees.py, pack_far.py"""
# размер карты веточки в метрах, число клеток
SPRIG=dict(linden=(.62,4),maple=(.78,4),birch=(.60,4),oak=(.62,4),hazel=(.62,4),elder=(.62,4),rose=(.42,4),hornbeam=(.50,4),larch=(.55,4),spruce=(.80,6),fir=(.70,4),pine=(.55,4))
# порядок клеток атласа 8x8 по 512 px; первые 40 есть и в зимнем атласе
CELLS=[(n,k) for n in('linden','maple','birch','oak','hazel','elder','rose','hornbeam','larch') for k in range(4)]
CELLS+=[(None,0)]*4+[('spruce',k) for k in range(6)]+[(None,0)]*2+[('fir',k) for k in range(4)]+[('pine',k) for k in range(4)]
# укрупнённые ветки для среднего плана: клетки по 256 px, собраны из тех же веточек; размер в метрах
CLUSTER=dict(linden=1.35,maple=1.5,birch=1.3,oak=1.35,larch=1.3,spruce=1.9,fir=1.7,pine=1.2)
CLUST={(n,k):(2048+256*(i%8),2048+256*(i//8)) for i,(n,k) in enumerate((n,k) for n in('linden','maple','birch','oak','larch') for k in range(3))}
CLUST.update({(n,k):(3072+256*(i%4),2560+256*(i//4)) for i,(n,k) in enumerate([('spruce',0),('spruce',1),('spruce',2),('spruce',3),('fir',0),('fir',1),('pine',0),('pine',1)])})
# виды: имя, высота меша в метрах. Порядок совпадает с номером вида в flora.gd
KINDS=[('spruce_a',18.),('spruce_b',18.),('spruce_c',18.),('pine_a',18.),('linden_a',14.),('maple_a',14.),('birch_a',14.),('hazel',1.9),
 ('oak_a',14.),('linden_b',14.),('birch_b',14.),('maple_b',14.),('larch',18.),('fir',18.),('elder',1.9),('rose',1.9),('hedge_wild',1.9),('hedge_cut',1.4),('spruce_d',18.),('oak_b',14.),
 ('spruce_young',4.),('maple_young',5.),('birch_young',6.),('spruce_e',18.)]
