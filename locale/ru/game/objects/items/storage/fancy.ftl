# machine draft
there-is-one-left = Остался один { $a1 }.
# machine draft
there-are-s-left = Осталось { $a2 ->
        [donut] пончиков
        [egg] яиц
        [candle] свечей
        [cigarette] сигарет
        [chocolate] конфет
        [nugget] наггетсов
        [wings] крылышек
        [fries] картофеля фри
        [pickle] огурчиков
       *[other] предметов
    }: { $a1 ->
        [no] 0
       *[other] { $a1 }
    }.
# machine draft
folded = сложено
# machine draft
ooh-free-coupon = о, бесплатный купон
# machine draft
remove-lighter = Убрать зажигалку
# BandaStation: code/datums/elements/surgery_aid.dm
remove = Убрать { $a1 }
# machine draft
theres-a-coupon-on-the-back-of = На обороте пачки есть купон! Его можно оторвать, когда она опустеет.
# machine draft
discarded-cigarette-packet = выброшенная пачка сигарет
    .gen = выброшенной пачки сигарет
    .dat = выброшенной пачке сигарет
    .acc = выброшенную пачку сигарет
    .ins = выброшенной пачкой сигарет
    .pre = выброшенной пачке сигарет
    .gender = female
# machine draft
an-old-cigarette-packet-with-the-back = Старая сигаретная пачка с оторванной задней стенкой, теперь не стоящая ровным счётом ничего.
