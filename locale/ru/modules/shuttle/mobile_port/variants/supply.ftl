# machine draft
kitchen-produce-freezer = кухонная морозильная камера для продуктов
# machine draft
produce-order-for-the-kitchen-deliver-to = Заказ продуктов для Кухни, доставьте шеф-повару как можно скорее.
# machine draft
order-had-the-following-orders-adjusted = В заказе №{ $a1 } ({ $a2 }) были скорректированы следующие позиции<br>{ $a3 }<br>.
# machine draft
goody-order-size-exceeds-free-shipping-l = Размер заказа Goody превышает лимит бесплатной доставки: взимается сбор за доставку { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }.
# BandaStation: code/modules/events/shuttle_loan/shuttle_loan_event.dm
cargo = Отдел снабжения: { $a1 }
# machine draft
cargo-order-rejected-due-to-lack-of = Заказ карго №{ $a1 } отклонён из-за нехватки средств. Требуется кредитов: { $a3 }
# machine draft
cargo-order-has-shipped = Грузовой заказ №{ $a1 } отправлен.
# machine draft
have-been-charged-to-your-bank-account = {" "}С вашего банковского счёта списано { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }
# machine draft
nobody-department-order = никто (заказ отдела)
# machine draft
goody-crate-purchased-by = ящик с подарками — куплен: { $a1 }
# machine draft
goody-case-purchased-by = кейс с подарками — куплен: { $a1 }
# machine draft
order-was-cancelled-due-to-insufficient = Заказ №{ $a1 } ({ $a2 }) отменён из-за нехватки материалов на рынке!
# machine draft
crate-order = { CASE($a1, "nom") } — №{ $a2 }
    .gen = { CASE($a1, "gen") } — №{ $a2 }
    .dat = { CASE($a1, "dat") } — №{ $a2 }
    .acc = { CASE($a1, "acc") } — №{ $a2 }
    .ins = { CASE($a1, "ins") } — №{ $a2 }
    .pre = { CASE($a1, "pre") } — №{ $a2 }
    .gender = { GENDER($a1) }
# machine draft
contraband-found-on-cargo-shuttle-this-h = На грузовом шаттле обнаружена контрабанда. Она возвращена дроп-подом.
