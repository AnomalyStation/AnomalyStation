# machine draft
it-is-carrying = {"\u000A"}Оно несёт:
# machine draft
left-click-to-search = {"\u000A"}<b>Щёлкните левой кнопкой</b>, чтобы обыскать { CASE($a1, "acc") }.
# machine draft
left-click-to-remove = {"\u000A"}<b>Щёлкните левой кнопкой</b>, чтобы убрать { CASE($a1, "acc") }.
# machine draft
right-click-with-a-item-to-put = <b>Правый клик</b> с <b>предметом { $a1 }</b>, чтобы положить его в { CASE($a2, "acc") }.
# machine draft
right-click-to-quickly-remove = <b>Щёлкните правой кнопкой</b>, чтобы быстро убрать { CASE($a1, "acc") }.
# machine draft
right-click-with-a-mop-to-wet = <b>Щёлкните правой кнопкой</b> <b>шваброй</b>, чтобы намочить её.
# machine draft
crowbar-it-to-dump-its-mop-bucket = <b>Монтировкой</b> можно вылить ведро для швабры на { CASE($a1, "acc") }.
# machine draft
begins-to-dumping-the-contents-of-s = { CAPITALIZE(CASE($a1, "nom")) } начинает опорожнять ведро для швабры { CASE($a2, "gen") }.
# machine draft
you-begin-to-dump-the-contents-of = Вы начинаете вываливать содержимое ведра для швабры { CASE($a1, "gen") }...
# machine draft
you-dumped-the-contents-of-s-mop = Вы вываливаете содержимое ведра для швабры { CASE($a1, "gen") } в { CASE($a2, "acc") }.
# machine draft
you-dumped-the-contents-of-s-mop-2 = Вы вываливаете содержимое ведра для швабры { CASE($a1, "gen") } на пол.
# BandaStation: code/datums/components/bayonet_attachable.dm
already-has = уже имеется { $a1 }!
# BandaStation: code/datums/components/seclight_attachable.dm
attached = прикрепление { CASE($a1, "gen") }
# machine draft
empty = пусто!
# machine draft
placed = { $a1 ->
        [floor] пол уложен
       *[wall] стена возведена
    }
# BandaStation: code/game/objects/items/devices/vaporizer.dm
removed = батарея извлечена
# machine draft
already-soaked = уже пропитано!
# machine draft
doused-mop = швабра смочена
# machine draft
cannot-be-inserted = это не вставить!
# machine draft
sign-rack-is-full = стойка для знаков заполнена!
# machine draft
mop-bucket-is-empty = ведро для швабры пустое!
# machine draft
starts-dumping = опорожняет { CASE($a1, "acc") }...
# machine draft
started-dumping = опорожнение: { $a1 }...
# machine draft
dumped = опорожнено: { $a1 }
# machine draft
detached = отсоединено: { $a1 }
# machine draft
removed-2 = снято: { $a1 }
# machine draft
insert = Вставить { CASE($a1, "acc") }
# machine draft
insert-into = Положить { CASE($a1, "acc") } в { CASE($a2, "acc") }
# machine draft
remove = Убрать { CASE($a1, "acc") }
# machine draft
wet = Намочить { CASE($a1, "acc") }
# machine draft
fill-mop-bucket = Наполнить ведро для швабры
# machine draft
search-cart = Обыскать тележку
# machine draft
dump-s-mop-bucket-on = Вылить ведро из { CASE($a1, "gen") } на { CASE($a2, "acc") }
