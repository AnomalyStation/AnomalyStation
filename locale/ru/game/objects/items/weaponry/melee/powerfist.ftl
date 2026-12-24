# machine draft
youll-need-to-get-closer-to-see = Чтобы разглядеть больше, нужно подойти ближе.
# machine draft
it-has-mounted-onto-it = На него установлен { $a1 }.
# machine draft
can-be-removed-with-a-screwdriver = Можно снять <b>отвёрткой</b>.
# machine draft
use-a-wrench-to-change-the-valve = Используйте <b>гаечный ключ</b>, чтобы изменить мощность клапана. Текущая мощность - уровень <b>{ $a1 }</b>.
# machine draft
piston-strength-set-to = сила поршня задана: { $a1 }
# machine draft
no-tank-present = баллона нет
# machine draft
a-tank-is-already-present-remove-it = Баллон уже установлен, сначала извлеките его отвёрткой.
# machine draft
is-too-small-for = { CAPITALIZE(CASE($a1, "nom")) } слишком мал{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } для { CASE($a2, "gen") }.
# machine draft
currently-has-no-tank-attached-to-it = К { CASE($a1, "dat") } сейчас не подключён баллон.
# machine draft
you-detach-from = Вы отсоединяете { CASE($a1, "acc") } от { CASE($a2, "gen") }.
# machine draft
already-has-a-tank = В { CASE($a1, "pre") } уже есть баллон.
# machine draft
you-hook-up-to = Вы подключаете { CASE($a1, "acc") } к { CASE($a2, "dat") }.
# machine draft
cant-operate-without-a-source-of-gas = { CAPITALIZE(CASE($a1, "nom")) } не может работать без источника газа!
# BandaStation: code/_onclick/item_attack.dm
you-dont-want-to-harm-other-living = Вы не хотите причинять вред другим живым существам!
# machine draft
s-tank-is-empty = Баллон { CASE($a1, "gen") } пуст!
# machine draft
s-powerfist-lets-out-a-dull-thunk = Силовой кулак { CASE($a1, "gen") } издаёт глухой стук, пока { CAPITALIZE(CASE($a2, "nom")) } бьёт { CASE($a4, "acc") }!
# machine draft
s-punches-you = { CAPITALIZE(CASE($a1, "nom")) } бьёт вас кулаком!
# machine draft
s-piston-ram-lets-out-a-weak = Поршневой таран { CASE($a1, "gen") } слабо шипит, ему нужно больше газа!
# machine draft
s-powerfist-lets-out-a-weak-hiss = Силовой кулак { CASE($a1, "gen") } слабо шипит, пока { CAPITALIZE(CASE($a2, "nom")) } бьёт { CASE($a4, "acc") }!
# machine draft
s-punch-strikes-with-force = Удар { CASE($a1, "gen") } бьёт с силой!
# machine draft
s-powerfist-lets-out-a-loud-hiss = Силовой кулак { CASE($a1, "gen") } громко шипит, пока { CAPITALIZE(CASE($a2, "nom")) } бьёт { CASE($a4, "acc") }!
# machine draft
you-cry-out-in-pain-as-s = Вы вскрикиваете от боли, когда удар { CASE($a1, "gen") } отбрасывает вас назад!
# BandaStation: modular_bandastation/translations/public/ru_names/power-fist.toml
power-fist = силовая перчатка
    .gen = силовой перчатки
    .dat = силовой перчатке
    .acc = силовую перчатку
    .ins = силовой перчаткой
    .pre = силовой перчатке
    .gender = female
# machine draft
a-metal-gauntlet-with-a-piston-powered = Металлическая перчатка с поршневым тараном сверху — чтобы удар вышел с дополнительным «ух».
