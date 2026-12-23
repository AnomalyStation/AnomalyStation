# BandaStation: code/game/machinery/civilian_bounty/bounty_machinery.dm
please-insert-your-id-first = Пожалуйста, вставьте сначала ID карту.
# BandaStation: code/game/machinery/civilian_bounty/bounty_machinery.dm
please-accept-a-new-civilian-bounty-firs = Пожалуйста, возьмите сначала новый заказ.
# BandaStation: code/game/machinery/civilian_bounty/bounty_machinery.dm
civilian-bounty = Гражданский заказ:{" "}
# BandaStation: code/game/machinery/civilian_bounty/bounty_machinery.dm
target-applicable = Цель применима.
# BandaStation: code/game/machinery/civilian_bounty/bounty_machinery.dm
not-applicable = Цель неприменима.
# machine draft
bounty-target-found-x = { $a1 ->
        [s] Цели заказов
       *[other] Цель заказа
    }: найдено x{ $a2 }.{" "}
# BandaStation: code/game/machinery/civilian_bounty/bounty_machinery.dm
no-applicable-target-found-aborting = Цель заказа не обнаружена. Отмена.{" "}
# machine draft
x-bount-completed-please-give-your-bount = Выполнено заказов: { $a1 }! Пожалуйста, передайте { $a3 ->
        [s] кубы наград
       *[other] куб награды
    } в карго для скорой автоматической выплаты.{" "}
# BandaStation: code/game/machinery/civilian_bounty/bounty_machinery.dm
activates = { CAPITALIZE(CASE($a1, "nom")) } активируется!
# BandaStation: code/game/machinery/civilian_bounty/bounty_machinery.dm
try-again-in = попробуйте еще раз через { $a1 }!
# BandaStation: code/game/machinery/civilian_bounty/bounty_machinery.dm
requesting-id-card-has-no-job-assignment = Запрашиваемая ID карта не имеет зарегистрированной должности!
# BandaStation: code/game/machinery/civilian_bounty/bounty_machinery.dm
inserts-into = { CAPITALIZE(CASE($a1, "nom")) } вставляет { CASE($a2, "acc") } в { CASE($a3, "acc") }.
# BandaStation: code/game/machinery/civilian_bounty/bounty_machinery.dm
you-insert-into = Вы вставляете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# BandaStation: code/game/machinery/civilian_bounty/bounty_machinery.dm
that-slot-is-empty = Этот слот пуст!
# BandaStation: code/game/machinery/civilian_bounty/bounty_machinery.dm
gets-from = { CAPITALIZE(CASE($a1, "nom")) } получает { CASE($a2, "acc") } из { CASE($a3, "gen") }.
# BandaStation: code/game/machinery/civilian_bounty/bounty_machinery.dm
you-get-from = Вы получаете { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# machine draft
this-bounty-is-marked-as-high-priority = </br>Эта награда отмечена как <b>высокоприоритетная</b> и принесёт <b>1.5x</b> от обычной выплаты!
# machine draft
printer-spooling = принтер в очереди!
# machine draft
paper-bounties = бумага - Заказы
# machine draft
nanotrasen-cargo-bounties = <center><h2>Грузовые заказы Нанотрейзен</h2></center>
# machine draft
quantity-requested-reward-cr-cut-cr = <h3>{ $a1 }</h3>{"\u000A"}{"\u0009"}{"\u0009"}{"\u0009"}<ul>{"\u000A"}{"\u0009"}{"\u0009"}{"\u0009"}<li>Запрошено количество: <i>{ $a2 }</i>{"\u000A"}{"\u0009"}{"\u0009"}{"\u0009"}<li>Награда: <b>{ $a3 }</b> кр.</li>{"\u000A"}{"\u0009"}{"\u0009"}{"\u0009"}<li>Доля: <b>{ $a4 }</b> кр.</li>{"\u000A"}{"\u0009"}{"\u0009"}{"\u0009"}</ul>
# BandaStation: code/game/machinery/civilian_bounty/bounty_machinery.dm
you-link-with-in-buffer = Вы привязываете { CASE($a1, "acc") } к { $a2 } с помощью буффера { CASE($a3, "gen") }.
# BandaStation: code/game/machinery/civilian_bounty/bounty_machinery.dm
begins-to-beep-loudly = { CAPITALIZE(CASE($a1, "nom")) } начинает громко гудеть!
# machine draft
your-bounty-has-been-completed-for-match = Ваш заказ ({ $a1 }) засчитан: он совпал с выполненным заказом станции!
