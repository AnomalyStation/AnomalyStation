# machine draft
wait-a-second-you-just-looked-at = Погодите... вы только что посмотрели на свой же { CASE($a1, "acc") }!
# machine draft
wait-a-second-was-that-a = Погодите-ка... это была...
# machine draft
shamefully-bops-self-with = { CAPITALIZE(CASE($a1, "nom")) } стыдливо стукает себя { CASE($a4, "ins") }.
# machine draft
you-shamefully-bop-yourself-with-your = Вы со стыдом бьёте себя своим { CASE($a1, "ins") }.
# machine draft
you-hear-a-dull-thud = Вы слышите глухой удар!
# machine draft
nevermind-mustve-been-your-imagination = Неважно... должно быть, вам показалось...
# machine draft
phew-you-moved-away-before-noticed-you = Фух... вы отошли раньше, чем { CASE($a1, "nom") } заметил{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] и
       *[male] {""}
    }, что вы видели { WORD($a2) } { CASE($a3, "acc") }...
# machine draft
bops-with-much-harder-than-intended-send = { CAPITALIZE(CASE($a1, "nom")) } шлёпает { CASE($a2, "acc") } { CASE($a4, "ins") } гораздо сильнее, чем планировал{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] и
       *[male] {""}
    }, отправляя { CASE($a5, "acc") } в полёт!
# machine draft
you-bop-with-your-much-harder-than = Вы шлёпаете { CASE($a1, "acc") } { CASE($a2, "ins") } гораздо сильнее, чем планировали, отправляя { CASE($a3, "acc") } в полёт!
# BandaStation: code/datums/elements/high_fiver.dm
you-hear-a-sickening-sound-of-flesh = Вы слышите противный звук удара плоти о плоть!
# machine draft
bops-you-incredibly-hard-with-sending-yo = { CAPITALIZE(CASE($a1, "nom")) } невероятно сильно бьёт вас { CASE($a3, "ins") }, отправляя вас в полёт!
# machine draft
bops-with = { CAPITALIZE(CASE($a1, "nom")) } стукает { CASE($a2, "acc") } { CASE($a4, "ins") }!
# machine draft
you-bop-with-your = Вы бьёте { CASE($a1, "acc") } своим { CASE($a2, "ins") }!
# machine draft
bops-you-with = { CAPITALIZE(CASE($a1, "nom")) } бьёт вас { CASE($a3, "ins") }!
# machine draft
you-dont-think-you-can-give-this = Вам кажется, что вы не можете дать этому подзатыльник!
# machine draft
you-cant-noogie-no-skin-on-head = Вы не можете натереть макушку { CASE($a1, "dat") }: на голове нет кожи!
# machine draft
on-sensitive-antennae = {" "}по чувствительным антеннам
# machine draft
on-your-highly-sensitive-antennae = на ваших очень чувствительных антеннах
# machine draft
begins-giving-a = { CAPITALIZE(CASE($a1, "nom")) } начинает натирать кулаком голову { CASE($a2, "gen") }!
# machine draft
you-start-giving-a = Вы начинаете натирать кулаком голову { CASE($a1, "gen") }!
# machine draft
starts-giving-you-a = { CAPITALIZE(CASE($a1, "nom")) } начинает натирать вам голову кулаком!
# machine draft
you-fail-to-give-a-noogie = Вам не удаётся потереть кулаком голову { CASE($a1, "dat") }!
# machine draft
fails-to-give-you-a-noogie = { CAPITALIZE(CASE($a1, "nom")) } не удаётся потереть вас кулаком по голове!
# machine draft
youre-too-tired-to-continue-giving-a = Вы слишком устали, чтобы продолжать тереть { CASE($a1, "acc") } кулаком по голове!
# machine draft
is-too-tired-to-continue-giving-you = { CAPITALIZE(CASE($a1, "nom")) } слишком устал{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    }, чтобы продолжать тереть вас кулаком по голове!
# machine draft
continues-noogieing = { CAPITALIZE(CASE($a1, "nom")) } продолжает тереть кулаком голову { CASE($a2, "gen") }!
# machine draft
you-continue-giving-a-noogie = Вы продолжаете делать { CASE($a1, "dat") } нуги!
# machine draft
continues-giving-you-a-noogie = { CAPITALIZE(CASE($a1, "nom")) } продолжает делать вам нуги!
# machine draft
you-hear-someone-get-the-everloving-shit = Вы слышите, как кого-то отвесили так, что мало не покажется!
# machine draft
you-see-scoff-and-pull-back-arm = Вы видите, как { CASE($a1, "nom") } усмехается и отводит руку, а затем внезапно оказываетесь на земле с жутким звоном в ушах!
# machine draft
facepalms = { CAPITALIZE(CASE($a1, "nom")) } бьёт себя ладонью по лицу!
# machine draft
you-facepalm = Вы бьёте себя ладонью по лицу.
# machine draft
you-hear-a-slap = Вы слышите шлепок.
# machine draft
slaps-in-the-face-trying-to-wake = { CAPITALIZE(CASE($a1, "nom")) } даёт { CASE($a2, "dat") } пощёчину, пытаясь разбудить { CASE($a3, "acc") }!
# machine draft
you-slap-in-the-face-trying-to = Вы даёте { CASE($a1, "dat") } пощёчину, пытаясь разбудить { CASE($a2, "acc") }!
# machine draft
slaps-in-the-face = { CAPITALIZE(CASE($a1, "nom")) } даёт { CASE($a2, "dat") } пощёчину!
# machine draft
you-slap-in-the-face = Вы даёте { CASE($a1, "dat") } пощёчину!
# machine draft
gives-a-slap-on-the-wrist = { CAPITALIZE(CASE($a1, "nom")) } шлёпает { CASE($a2, "acc") } по рукам!
# machine draft
you-give-a-slap-on-the-wrist = Вы шлёпаете { CASE($a1, "acc") } по рукам!
# machine draft
slaps = { CAPITALIZE(CASE($a1, "nom")) } шлёпает { CASE($a2, "acc") }!
# machine draft
you-slap = Вы шлёпаете { CASE($a1, "acc") }!
# machine draft
slaps-hand-on = { CAPITALIZE(CASE($a1, "nom")) } хлопает ладонью по { CASE($a3, "dat") }.
# machine draft
you-slap-your-hand-on = Вы хлопаете рукой по { CASE($a1, "dat") }.
# machine draft
slams-fist-down-on = { CAPITALIZE(CASE($a1, "nom")) } бьёт кулаком по { CASE($a3, "dat") }!
# machine draft
you-slam-your-fist-down-on = Вы бьёте кулаком по { CASE($a1, "dat") }!
# machine draft
you-cant-act-gentlemanly-when-youre-lyin = Вы не можете вести себя по-джентльменски, лёжа на полу!
# machine draft
offers-hand-to-looking-to-help-them = { CAPITALIZE(CASE($a1, "nom")) } протягивает руку { CASE($a3, "dat") }, собираясь помочь { GENDER($a3) ->
        [female] ей
        [plural] им
       *[male] ему
    } встать!
# machine draft
you-offer-your-hand-to-try-to = Вы протягиваете { CASE($a1, "dat") } руку, пытаясь помочь подняться!
# machine draft
extends-out-hand = { CAPITALIZE(CASE($a1, "nom")) } протягивает руку.
# machine draft
you-extend-out-your-hand = Вы протягиваете руку.
# machine draft
helps-up = { CAPITALIZE(CASE($a1, "nom")) } помогает { CASE($a2, "dat") } встать!
# machine draft
you-help-up = Вы помогаете { CASE($a1, "dat") } встать!
# machine draft
you-hear-someone-helping-someone-else-up = Вы слышите, как кто-то помогает кому-то подняться!
# machine draft
you-take-s-hand-letting-help-your = Вы берёте { CASE($a1, "acc") } за руку, позволяя { CASE($a2, "dat") } помочь вам подняться! Как мило с { GENDER($a1) ->
        [female] её
        [plural] их
       *[male] его
    } стороны!
# machine draft
takes-your-hand-allowing-you-to-pull = { CAPITALIZE(CASE($a1, "nom")) } берёт вас за руку, позволяя вам тянуть { CASE($a2, "acc") } за собой.
# machine draft
you-take-s-hand-which-allows-to = Вы берёте { CASE($a1, "acc") } за руку, что позволяет { CASE($a2, "dat") } вести вас за собой. Как вежливо!
# machine draft
why-would-you-try-stealing-your-own = Зачем вам красть собственные ботинки?
# machine draft
starts-stealing-s = { CAPITALIZE(CASE($a1, "nom")) } начинает красть { CASE($a3, "acc") } { CASE($a2, "gen") }!
# machine draft
you-start-stealing-s = Вы начинаете красть { CASE($a2, "acc") } { CASE($a1, "gen") }...
# machine draft
starts-stealing-your = { CAPITALIZE(CASE($a1, "nom")) } начинает красть ваш { CASE($a2, "acc") }!
# machine draft
stole-s = { CAPITALIZE(CASE($a1, "nom")) } украл{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } { CASE($a3, "acc") } у { CASE($a2, "gen") }!
# machine draft
you-stole-s = Вы украли { CASE($a2, "acc") } у { CASE($a1, "gen") }!
# machine draft
stole-your = { CAPITALIZE(CASE($a1, "nom")) } украл{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } у вас { CASE($a2, "acc") }!
# BandaStation: code/game/objects/items/hand_items.dm
you-blow-at = Вы отправляете { CASE($a1, "acc") } { CASE($a2, "dat") }!
# machine draft
leans-in-slightly-offering-a-kiss = { CAPITALIZE(CASE($a1, "nom")) } слегка наклоняется, предлагая поцелуй{ $a2 }!
# machine draft
you-lean-in-slightly-indicating-youd-lik = Вы слегка наклоняетесь, показывая, что хотите предложить поцелуй{ $a1 }!
# machine draft
you-give = Вы дарите { CASE($a1, "dat") } { CASE($a2, "acc") }!
# machine draft
gives-you = { CAPITALIZE(CASE($a1, "nom")) } дарит вам { CASE($a2, "acc") }!
# BandaStation: code/game/objects/items/hand_items.dm
is-hit-by = { CAPITALIZE(CASE($a2, "nom")) } попадает по { CASE($a1, "dat") }.
# BandaStation: code/game/objects/items/hand_items.dm
youre-hit-by = { CAPITALIZE(CASE($a1, "nom")) } попадает по вам!
# machine draft
stumbles-slightly-turning-a-bright-red = слегка спотыкается, становясь ярко-красным!
# machine draft
you-lose-control-of-your-limbs-for = Вы на миг теряете контроль над конечностями, пока кровь приливает к лицу, окрашивая его в ярко-красный!
# machine draft
stammers-softly-for-a-moment-before-chok = тихо запинается на мгновение, а затем давится чем-то!
# machine draft
you-feel-your-tongue-disappear-down-your = Вы чувствуете, как язык проваливается в горло, пока вы пытаетесь вспомнить, как говорить!
# machine draft
locks-up-with-a-stunned-look-on = замирает с ошеломлённым лицом, уставившись на { CASE($a2, "acc") }!
# machine draft
the-ceiling = потолок
# machine draft
your-brain-completely-fails-to-process-w = Ваш мозг совершенно не может осмыслить произошедшее, и вы застываете на месте, глядя на { CASE($a1, "acc") } целую вечность!
# machine draft
whoa = Ого! { $a1 }
# machine draft
has-a-funny-look-on-face = У { CASE($a1, "gen") } забавное выражение лица.
# machine draft
wow-that-is-a-strong-after-taste = Ух ты, какой сильный привкус чеснока!
# machine draft
youve-already-blessed-with-your-heart-an = Вы уже благословили { CASE($a1, "acc") } всем сердцем и душой.
# machine draft
theres-not-enough-nutrition-in-for-it = В { CASE($a1, "pre") } недостаточно питательности, чтобы это считалось полноценной едой.
# machine draft
you-deliver-a-chefs-kiss-over-declaring = Вы целуете кончики пальцев над { CASE($a1, "ins") }, объявляя блюдо идеальным.
# machine draft
delivers-a-chefs-kiss-over = { CAPITALIZE(CASE($a1, "nom")) } делает поцелуй шеф-повара над { CASE($a2, "ins") }.
# machine draft
looks-down-at-your-before-trying-to = { CAPITALIZE(CASE($a1, "nom")) } опускает взгляд на ваш предмет «{ $a2 }» и пытается отвести глаза, но слишком поздно!
# machine draft
sees-the-fear-in-your-eyes-as = <b>{ CAPITALIZE(CASE($a1, "nom")) } видит страх в ваших глазах, пока вы пытаетесь отвести взгляд от { CASE($a3, "gen") }!</b>
# machine draft
you-cant-bring-yourself-to-noogie-you = Вы не можете заставить себя сделать «крапивку» { CASE($a1, "dat") }! Вы не хотите никому навредить...
# machine draft
scoffs-at-s-advance-winds-up-and = { CAPITALIZE(CASE($a1, "nom")) } презрительно фыркает в ответ на попытку { CASE($a2, "gen") }, замахивается и с силой сбивает наглеца на пол!
# machine draft
the-nerve-you-wind-back-your-hand = Какая наглость! Вы замахиваетесь и бьёте { CASE($a1, "acc") } так сильно, что сбиваете с ног!
# machine draft
wait-a-second-you-didnt-make-this = Постойте, этот { $a1 } сделан не вами. Как можно выдавать его за свой?
# machine draft
on-the-cheek = {" "}в щёку
# machine draft
blows-at = <b>{ $a1 }</b> посылает { CASE($a2, "acc") } { CASE($a3, "dat") }!
# machine draft
gives = <b>{ $a1 }</b> дарит { CASE($a2, "dat") } { CASE($a3, "acc") }!!
# machine draft
blown-by = { CASE($a1, "nom") } от { CASE($a2, "gen") }
    .gen = { CASE($a1, "gen") } от { CASE($a2, "gen") }
    .dat = { CASE($a1, "dat") } от { CASE($a2, "gen") }
    .acc = { CASE($a1, "acc") } от { CASE($a2, "gen") }
    .ins = { CASE($a1, "ins") } от { CASE($a2, "gen") }
    .pre = { CASE($a1, "pre") } от { CASE($a2, "gen") }
    .gender = { GENDER($a1) }
