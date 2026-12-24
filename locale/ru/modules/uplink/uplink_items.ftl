# BandaStation: code/modules/uplink/uplink_items.dm
materializes-into-your-hands = { CAPITALIZE(CASE($a1, "nom")) } материализуется в вашей руке!
# BandaStation: code/modules/uplink/uplink_items.dm
materializes-onto-the-floor = { CAPITALIZE(CASE($a1, "nom")) } материализуется на полу!
# machine draft
void-where-prohibited = Недействительно там, где запрещено.
# machine draft
not-recommended-for-children = Не рекомендуется детям.
# machine draft
contains-small-parts = Содержит мелкие детали.
# machine draft
check-local-laws-for-legality-in-region = Уточняйте законность в вашем регионе по местным законам.
# machine draft
do-not-taunt = Не дразнить.
# machine draft
not-responsible-for-direct-indirect-inci = Мы не несём ответственности за прямой, косвенный, случайный или последующий ущерб, возникший из-за любого дефекта, ошибки или отказа в работе.
# machine draft
keep-away-from-fire-or-flames = Беречь от огня и открытого пламени.
# machine draft
product-is-provided-as-is-without-any = Товар предоставляется «как есть», без каких-либо подразумеваемых или явных гарантий.
# machine draft
as-seen-on-tv = Как по телевизору.
# machine draft
for-recreational-use-only = Только для развлекательных целей.
# machine draft
use-only-as-directed = Использовать только по назначению.
# machine draft
n16-sales-tax-will-be-charged-for = С заказов, оформленных в пределах Космической Небраски, взимается налог с продаж 16%.
# machine draft
off = { CASE($a1, "nom") } (скидка { $a2 }%!)
    .gen = { CASE($a1, "gen") } (скидка { $a2 }%!)
    .dat = { CASE($a1, "dat") } (скидка { $a2 }%!)
    .acc = { CASE($a1, "acc") } (скидка { $a2 }%!)
    .ins = { CASE($a1, "ins") } (скидка { $a2 }%!)
    .pre = { CASE($a1, "pre") } (скидка { $a2 }%!)
    .gender = { GENDER($a1) }
# machine draft
normally-costs-tc-all-sales-final = Обычная цена: { $a1 } ТК. Возврату и обмену не подлежит. { $a2 }
