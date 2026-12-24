# machine draft
requisition-form = бланк заявки — №{ $a1 } ({ $a2 })
# machine draft
supply-requisition = <h2>Заявка на поставки: { $a1 }</h2>
# machine draft
order = Заказ №{ $a1 }<br/>
# machine draft
time-of-order = Время заказа: { $a1 }<br/>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
shift-time = Время смены: { $a1 }
# machine draft
item = Предмет: { $a1 }<br/>
# machine draft
access-restrictions = Ограничения доступа: { $a1 }<br/>
# machine draft
requested-by = Запросил: { $a1 }<br/>
# machine draft
paid-by = Оплатил: { $a1 }<br/>
# machine draft
rank = Ранг: { $a1 }<br/>
# machine draft
comment = Комментарий: { $a1 }<br/>
# machine draft
shipping-manifest = грузовая накладная - { $a1 }
# machine draft
grouped-item-crate = (ящик с группой предметов)
# machine draft
shipping-manifest-2 = <h2>Грузовая накладная: { $a1 }</h2>
# machine draft
direct-purchase-from = Прямая покупка у { CASE($a1, "gen") }<br/>
# machine draft
purchased-by = {" "}- Купил { $a1 }
# machine draft
order-2 = { $a1 ->
        [s] Заказы
       *[other] Заказ
    }: { $a2 }<br/>
# machine draft
destination = Пункт назначения: { $a1 }<br/>
# machine draft
contents = Содержимое: <br/>
# machine draft
stamp-below-to-confirm-receipt-of-goods = <h4>Поставьте печать ниже, чтобы подтвердить получение товара:</h4>
# machine draft
text = { WORD($a1) }{ WORD($a2) }
