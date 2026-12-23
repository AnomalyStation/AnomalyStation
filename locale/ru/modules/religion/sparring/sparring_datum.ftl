# machine draft
using-guns = использование оружия
# machine draft
using-grenades = используя гранаты
# machine draft
using-melee-weapons = с помощью оружия ближнего боя
# machine draft
using-non-ceremonial-weapons = используя неподобающее оружие
# machine draft
leaving-the-arena = покидая арену
# machine draft
violation-no = Нарушение! Нет { CASE($a1, "gen") }!
# machine draft
you-get-a-bad-feeling-for-interfering = У вас дурное предчувствие... из-за вмешательства в спарринг { CASE($a1, "gen") }...
# machine draft
has-punished-you-for-interfering-with-s = { CAPITALIZE(CASE($a1, "nom")) } наказывает вас за вмешательство в спарринг { CASE($a2, "gen") }!
# machine draft
brands-your-flesh-for-interfering-with-s = { CAPITALIZE(CASE($a1, "nom")) } клеймит вашу плоть за вмешательство в спарринг { CASE($a2, "gen") }!!
# machine draft
divine-intervention = божественное вмешательство
# machine draft
the-match-was-flubd-no-winners-no = Матч сорван! Нет ни победителей, ни проигравших. Вы можете перезапустить матч с другим контрактом.
# machine draft
the-match-was-flubd-no-winners-no-2 = Матч сорван! Ни победителей, ни проигравших.
# machine draft
has-won = { CAPITALIZE($a1) } { $a2 } ПОБЕДИЛ{ GENDER($a2) ->
       *[male] {""}
        [female] А
        [neuter] О
        [plural] И
    }!
# machine draft
disqualified = { CAPITALIZE(CASE($a1, "nom")) } дисквалифицирован{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
you-may-want-to-heal-up-the = Вам стоит подлечить проигравшего.
# machine draft
your-bible-will-heal-the-loser-for = {" "}Ваша Библия на какое-то время исцелит проигравшего.
# machine draft
youve-won-favor-with = Вы заслужили благосклонность { CASE($a1, "gen") }!
# machine draft
youve-won-all-of-s-money = Вы выиграли все деньги { CASE($a1, "gen") }!
# machine draft
youve-won-s-soul = Вы завладели ДУШОЙ { CASE($a1, "gen") }!
# machine draft
is-angry-you-lost-in-their-name = { CAPITALIZE(CASE($a1, "nom")) } зол{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }, что вы проиграли в { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } честь!
# machine draft
is-enraged-by-your-lackluster-sparring-r = { CAPITALIZE(CASE($a1, "nom")) } приходит в ярость от вашего жалкого послужного списка в спаррингах!
# machine draft
you-have-been-excommunicated-you-are-no = Вы отлучены от церкви! Вы больше не священны!
# machine draft
youve-lost-all-your-money-to = Вы проиграли все деньги { CASE($a1, "dat") }!
# machine draft
youve-lost-ownership-over-your-soul-to = Вы потеряли власть над своей душой в пользу { CASE($a1, "gen") }!
# machine draft
is-not-entertained-from-a-matched-decide = { CAPITALIZE(CASE($a1, "nom")) } не видит ничего занимательного в поединке, решённом нарушениями. Милость не дарована...
