# machine draft
purchased-by = {" "}- Купил { $a1 }
# machine draft
s-mining-order = Шахтёрский заказ { CASE($a1, "gen") }
# machine draft
s-materials-order = Заказ материалов { CASE($a1, "gen") }
# machine draft
requested-sheets-available-sheets-adjust = { CAPITALIZE(CASE($a1, "nom")) }: запрошено={ $a2 } листов, доступно={ $a3 } листов, скорректировано={ $a4 } листов.
# machine draft
order-cancelled-due-to-insufficient-shee = { CASE($a1, "nom") }: заказ отменён из-за нехватки листов на рынке.
# machine draft
canister = баллон ({ $a1 })
    .gen = баллона ({ $a1 })
    .dat = баллону ({ $a1 })
    .acc = баллон ({ $a1 })
    .ins = баллоном ({ $a1 })
    .pre = баллоне ({ $a1 })
    .gender = male
# machine draft
contains-a-canister-of = Содержит баллон: { $a1 }.
# machine draft
canister-crate = ящик с баллоном { CASE($a1, "gen") }
    .gen = ящика с баллоном { CASE($a1, "gen") }
    .dat = ящику с баллоном { CASE($a1, "gen") }
    .acc = ящик с баллоном { CASE($a1, "gen") }
    .ins = ящиком с баллоном { CASE($a1, "gen") }
    .pre = ящике с баллоном { CASE($a1, "gen") }
    .gender = male
