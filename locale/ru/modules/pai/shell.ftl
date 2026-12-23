# machine draft
s-current-form-isnt-able-to-be = { CAPITALIZE(CASE($a1, "nom")) } в текущей форме нельзя нести!
# machine draft
text = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }
# machine draft
dematerialises = { CAPITALIZE(CASE($a1, "nom")) } дематериализуется!
# machine draft
appears-in-a-flash-of-light = { CAPITALIZE(CASE($a1, "nom")) } появляется во вспышке света!
# machine draft
composite-engaged = композит включён: { $a1 ->
        [bat] летучая мышь
        [butterfly] бабочка
        [cat] кот
        [chicken] курица
        [corgi] корги
        [crow] ворона
        [duffel] вещмешок
        [fox] лиса
        [frog] лягушка
        [hawk] ястреб
        [lizard] ящерица
        [monkey] обезьяна
        [mouse] мышь
        [rabbit] кролик
        [repairbot] ремонтный бот
        [kitten] котёнок
        [puppy] щенок
        [spider] паук
       *[other] { $a1 }
    }
# machine draft
cant-do-that-here = здесь так нельзя
# machine draft
emitter-repair-incomplete = ремонт излучателя не завершён
# machine draft
emitters-are-disabled = излучатели отключены
# machine draft
emitters-recycling = излучатели восстанавливаются...
# machine draft
lays-down-for-a-moment = ложится на минутку...
# machine draft
perks-up-from-the-ground = приподнимается с пола.
