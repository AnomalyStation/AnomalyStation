# machine draft
text = "{ $a1 }"
# machine draft
you-have-lost-the-approval-of = Вы потеряли одобрение { CASE($a1, "gen") }.
# machine draft
return-to-an-altar-to-reform-your = Вернитесь к алтарю, чтобы воссоздать свою секту.
# machine draft
you-are-merely-a-deacon-of-and = Вы всего лишь дьякон { CASE($a1, "gen") } и поэтому не можете проводить обряды.
# machine draft
you-are-currently-at-favor-with = Ваше расположение у { CASE($a2, "gen") } сейчас: { $a1 }.
# machine draft
refuses-to-heal-this-metallic-taint = { CAPITALIZE(CASE($a1, "nom")) } отказывается лечить это металлическое заражение!
# machine draft
heals-with-the-power-of = { CAPITALIZE(CASE($a1, "nom")) } исцеляет { CASE($a2, "acc") } силой { CASE($a3, "gen") }!
# machine draft
may-the-power-of-compel-you-to = Да исцелит вас сила { CASE($a1, "gen") }!
# machine draft
charges-with-the-power-of = { CAPITALIZE(CASE($a1, "nom")) } заряжает { CASE($a2, "acc") } силой { CASE($a3, "gen") }!
# machine draft
you-are-charged-by-the-power-of = Вас заряжает сила { CASE($a1, "gen") }!
# machine draft
scoffs-at-the-idea-of-healing-such = { CAPITALIZE(CASE($a1, "nom")) } презрительно усмехается при мысли о лечении такой плотской материи!
# machine draft
you-feel-charged-by-the-power-of = Вы чувствуете заряд силы { CASE($a1, "gen") }!
# machine draft
with-the-power-of = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } { CASE($a3, "acc") } силой { CASE($a4, "gen") }!
# machine draft
repairs-and-charges = чинит и заряжает
# machine draft
repairs = ремонтирует
# machine draft
the-inner-machinations-of-you = Тайная воля { CASE($a1, "gen") } { $a2 } вас!
# machine draft
does-not-accept-pity-amounts-of-power = { CAPITALIZE(CASE($a1, "nom")) } не принимает жалкие порции энергии.
# machine draft
you-offer-s-power-to-pleasing-them = Вы предлагаете силу { CASE($a1, "gen") } { CASE($a2, "dat") }, что радует { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    }.
# machine draft
the-candle-needs-to-be-lit-to = Свеча должна быть зажжена, чтобы её предложить!
# machine draft
is-pleased-with-your-sacrifice = { CAPITALIZE(CASE($a1, "nom")) } доволен вашей жертвой.
# machine draft
in-the-eyes-of-your-wealth-is = В глазах { CASE($a1, "gen") } ваше богатство - это ваша милость.
# machine draft
you-need-a-way-to-pay-for = Вам нужен способ оплатить лечение!
# machine draft
healing-from-costs-for-30-health = Лечение от { CASE($a1, "gen") } стоит { $a2 } { $a2 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    } за 30 здоровья!
# machine draft
barters-a-heal-for-from = { CAPITALIZE(CASE($a1, "nom")) } выменивает лечение за { CASE($a2, "acc") } у { CASE($a3, "gen") }!
# machine draft
needs-higher-level-creatures-to-fully-co = { CAPITALIZE(CASE($a1, "dat")) } нужны существа более высокого уровня, чтобы полностью постичь страдание. Вы не отягощены.
# machine draft
you-are-at-burden-level-9 = Ваш уровень нагрузки: { $a1 }/9.
# machine draft
you-are-not-burdened = Вы не обременены.
# machine draft
they-hold-no-burden = Они не несут бремени!
# machine draft
takes-on-s-burden = { CAPITALIZE(CASE($a1, "nom")) } берёт на себя бремя { CASE($a2, "gen") }!
# machine draft
has-already-empowered-them = { CAPITALIZE(CASE($a1, "nom")) } уже усилил их.
# machine draft
empowers-with-the-power-of = { CAPITALIZE(CASE($a1, "nom")) } наделяет { CASE($a2, "acc") } силой { CASE($a3, "gen") }!
# machine draft
the-power-of-has-made-you-harder = Сила { CASE($a1, "gen") } на время сделала вас сложнее для ранения!
# machine draft
does-not-have-enough-organic-slurry-for = У { CASE($a1, "gen") } недостаточно органической кашицы, чтобы { CAPITALIZE(CASE($a2, "nom")) } мог насладиться.
# machine draft
loves-organic-slurry = { CAPITALIZE(CASE($a1, "nom")) } любит органическую жижу.
# machine draft
you-have-sparring-matches-won-in-s = У вас есть выигранные спарринги во имя { CASE($a2, "gen") }, которые можно обменять: { $a1 }. Вы проиграли священных матчей: { $a3 }. После трёх проигрышей вы будете отлучены от церкви.
# machine draft
approves-of-your-slumber = { CAPITALIZE(CASE($a1, "nom")) } одобряет ваш сон.
# machine draft
approves-of-s-slumber = { CAPITALIZE(CASE($a1, "nom")) } одобряет сон { CASE($a2, "gen") }.
# machine draft
blesses-s-slumber = { CAPITALIZE(CASE($a1, "nom")) } благословляет сон { CASE($a2, "gen") }.
# machine draft
has-no-interest-in-blessing-the-waking = { CAPITALIZE(CASE($a1, "nom")) } не заинтересован{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } в благословении бодрствующих.
# machine draft
watches-over-s-eternal-rest = { CAPITALIZE(CASE($a1, "nom")) } охраняет вечный покой { CASE($a2, "gen") }.
# machine draft
may-the-power-of-compel-you-to-2 = Да исцелит вас сила { CASE($a1, "gen") }! Спасибо, что выбираете { CASE($a2, "acc") }!
# machine draft
has-no-respect-for-lower-creatures-and = { CAPITALIZE(CASE($a1, "nom")) } не уважает низших существ и отказывается посвящать вас в связанные честью.
