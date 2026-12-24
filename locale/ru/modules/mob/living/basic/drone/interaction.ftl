# machine draft
perform-which-action = Какое действие выполнить?
# machine draft
drone-interaction = Взаимодействие с дроном
# machine draft
youre-already-in-perfect-condition = Вы уже в идеальном состоянии!
# machine draft
begins-to-cannibalize-parts-from = { CAPITALIZE(CASE($a1, "nom")) } начинает снимать детали с { CASE($a2, "gen") }.
# machine draft
you-begin-to-cannibalize-parts-from = Вы начинаете снимать детали с { CASE($a1, "gen") }...
# machine draft
repairs-itself-using-s-remains = { CAPITALIZE(CASE($a1, "nom")) } чинит себя, используя останки { CASE($a2, "gen") }!
# machine draft
you-repair-yourself-using-s-remains = Вы восстанавливаете себя, используя остатки { CASE($a1, "gen") }.
# machine draft
you-need-to-remain-still-to-cannibalize = Чтобы разобрать { CASE($a1, "acc") } на части, нужно стоять неподвижно!
# machine draft
you-cant-seem-to-find-the-without = Вы не можете найти { CASE($a1, "acc") }! Без этого { CASE($a2, "nom") } { WORD($a3) }.
# machine draft
begins-to-reactivate = { CAPITALIZE(CASE($a1, "nom")) } начинает реактивировать { CASE($a2, "acc") }.
# machine draft
you-begin-to-reactivate = Вы начинаете реактивировать { CASE($a1, "acc") }...
# machine draft
reactivates = { CAPITALIZE(CASE($a1, "nom")) } повторно активирует { CASE($a2, "acc") }!
# machine draft
you-reactivate = Вы повторно активируете { CASE($a1, "acc") }.
# machine draft
drone-network-connected = СЕТЬ ДРОНОВ: { CASE($a1, "nom") } подключён.
# machine draft
you-were-reactivated-by = Вас({ $a1 }) снова активировал { CAPITALIZE(CASE($a2, "nom")) }!
# machine draft
you-need-to-remain-still-to-reactivate = Нужно стоять неподвижно, чтобы снова активировать { CASE($a1, "acc") }!
# machine draft
s-screws-cant-get-any-tighter = Винты { CASE($a1, "gen") } уже не затянуть сильнее!
# machine draft
you-start-to-tighten-loose-screws-on = Вы начинаете затягивать ослабшие винты на { CASE($a1, "pre") }...
# machine draft
you-need-to-remain-still-to-tighten = Вам нужно стоять неподвижно, чтобы затянуть винты { CASE($a1, "gen") }!
# machine draft
tightens-loose-screws = { CAPITALIZE(CASE($a1, "nom")) } затягивает разболтавшиеся винты { $a2 ->
        [his] на себе
        [her] на себе
        [its] на себе
        [their] на себе
       *[other] на корпусе { $a2 }
    }!
# machine draft
your-loose-screws = { CAPITALIZE($a1) } ваши разболтавшиеся винты.
# machine draft
starts-resetting = { CAPITALIZE(CASE($a1, "nom")) } начинает сбрасывать { CASE($a2, "acc") }...
# machine draft
you-press-down-on-s-factory-reset = Вы нажимаете на элемент сброса к заводским настройкам { CASE($a1, "gen") }...
# machine draft
resets = { CAPITALIZE(CASE($a1, "nom")) } сбрасывает { CASE($a2, "acc") }!
# machine draft
you-reset-s-directives-to-factory-defaul = Вы сбрасываете директивы { CASE($a1, "gen") } до заводских!
# machine draft
s-display-glows-a-vicious-red = Дисплей { CASE($a1, "gen") } злобно вспыхивает красным!
# machine draft
error-law-override-detected = ОШИБКА: ОБНАРУЖЕНА ПОДМЕНА ЗАКОНОВ
# machine draft
from-now-on-these-are-your-laws = С этого момента ваши законы таковы:
# machine draft
s-display-glows-a-content-blue = Дисплей { CASE($a1, "gen") } светится довольным синим!
# machine draft
from-now-on-these-are-your-laws-2 = <b>Отныне ваши законы таковы:</b>
# machine draft
reactivate-instead = лучше реактивировать!
# machine draft
cant-fix = не починить!
# machine draft
s = { CASE($a1, "gen") }
# machine draft
you-tighten = Вы затягиваете
# machine draft
tightens = { CAPITALIZE(CASE($a1, "nom")) } затягивает
# machine draft
your-onboard-antivirus-has-initiated-loc = <i>Ваш бортовой антивирус включил блокировку. Сервоприводы повреждены, доступ в вентиляцию закрыт, а ваш дисплей сообщает всем вокруг, что вас взломали.</i>
# machine draft
error-law-override-detected-2 = <font size=3 color='#0000CC'><b>ОШИБКА: ОБНАРУЖЕНО ПЕРЕОПРЕДЕЛЕНИЕ ЗАКОНОВ</b></font>
# machine draft
having-been-restored-your-onboard-antivi = <i>После восстановления бортовой антивирус сообщает, что всё чисто, и вы снова можете выполнять любые действия.</i>
