# machine draft
pricks-with = { CAPITALIZE(CASE($a1, "nom")) } колет { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# machine draft
you-begin-scanning-with = Вы начинаете сканировать { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
# machine draft
slides-the-needle-of-into-your-and = { CAPITALIZE(CASE($a1, "nom")) } вводит иглу { CASE($a2, "gen") } в вашу { CASE($a3, "acc") } и начинает нажимать кнопки.
# machine draft
you-read-the-s-screen = Вы читаете экран { CASE($a1, "gen") }:{"\u000A"}
# machine draft
blood-type = <span class='notice ml-1'>Группа крови: { $a1 }</span>{"\u000A"}
# machine draft
warning-dimensional-instability-detected = <span class='danger ml-1'>Внимание: обнаружена пространственная нестабильность. Введите стабилизаторы.</span>{"\u000A"}
# machine draft
warning-frankensteinian-revivification-i = <span class='danger ml-1'>Внимание: идёт франкенштейновское оживление.</span>{"\u000A"}
# machine draft
idiot-moved-with-a-needle-in-them = идиот двигался с иглой в себе
# machine draft
s-needle-is-ripped-out-tearing-a = Игла { CASE($a1, "gen") } вырвана, разрывая { CASE($a3, "acc") } { CASE($a2, "gen") }!
# machine draft
damnit-the-needle-is-torn-out-making = Чёрт! Игла вырвана, оставив крошечную дыру в { CASE($a1, "pre") } { CASE($a2, "pre") }.
# machine draft
is-incompatible = { CAPITALIZE(CASE($a1, "nom")) } несовместим{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
you-are-unable-to-read-s-screen = Вы не можете прочитать экран { CASE($a1, "gen") }!
# machine draft
warning-hypoxic-blood-oxygen-levels = <span class='danger ml-1'>Внимание: гипоксический уровень кислорода в крови.</span>{"\u000A"}
# machine draft
warning-dangerously-low-blood-flow = <span class='danger ml-1'>Внимание: опасно низкий кровоток.</span>{"\u000A"}
# machine draft
warning-toxic-buildup-detected-in-bloods = <span class='danger ml-1'>Внимание: в кровотоке обнаружено накопление токсинов.</span>{"\u000A"}
# machine draft
warning-hemo-aurificating-hexes-present = <span class='danger ml-1'>Внимание: обнаружены гемо-аурифицирующие проклятия.</span>{"\u000A"}
# machine draft
warning-dangerously-high-blood-pressure = <span class='danger ml-1'>Внимание: опасно высокое кровяное давление.</span>{"\u000A"}
# machine draft
warning-low-immune-cell-concentration = <span class='danger ml-1'>Внимание: низкая концентрация иммунных клеток.</span>{"\u000A"}
# machine draft
owww-the-needle-of-is-ripped-out = <b>ОЙ!</b> Игла { CASE($a1, "gen") } вырывается, оставляя небольшую дыру в { CASE($a2, "pre") }!
