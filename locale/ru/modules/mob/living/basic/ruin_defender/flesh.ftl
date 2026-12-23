# machine draft
the-skin-on-your-crawls = У вас по коже { CASE($a1, "gen") } бегут мурашки.
# machine draft
your-moves-on-its-own = { CAPITALIZE(CASE($a1, "nom")) } двигается без вашего участия!
# machine draft
s-suddenly-fastens-around = { CAPITALIZE(CASE($a2, "nom")) } { CASE($a1, "gen") } внезапно обхватывает { CASE($a3, "acc") }!
# machine draft
s-suddenly-spasms-towards = { CAPITALIZE(CASE($a2, "nom")) } { CASE($a1, "gen") } внезапно дёргается в сторону { CASE($a3, "gen") }!
# machine draft
tears-off-s-and-attaches-itself-in = { CAPITALIZE(CASE($a1, "nom")) } срывает { CASE($a3, "acc") } у { CASE($a2, "gen") } и прикрепляется на это место!
# machine draft
tears-off-your-and-attaches-itself-in = { CAPITALIZE(CASE($a1, "nom")) } срывает у вас { CASE($a2, "acc") } и прикрепляется на это место!
# machine draft
attaches-itself-to-where-s-used-to = { CAPITALIZE(CASE($a1, "nom")) } прикрепляется туда, где раньше { GENDER($a3) ->
        [female] была
        [neuter] было
        [plural] были
       *[other] был
    } { CASE($a3, "nom") } { CASE($a2, "gen") }!
# machine draft
attaches-itself-to-where-your-used-to = { CAPITALIZE(CASE($a1, "nom")) } прикрепляется туда, где раньше { GENDER($a2) ->
        [female] была
        [neuter] было
        [plural] были
       *[other] был
    } ваш{ GENDER($a2) ->
        [female] а
        [neuter] е
        [plural] и
       *[other] {""}
    } { CASE($a2, "nom") }!
# machine draft
begins-to-convulse-wildly = { CAPITALIZE(CASE($a3, "nom")) } { CASE($a1, "gen") } начинает дико биться в судорогах!
# machine draft
begins-flailing-around = { CAPITALIZE(CASE($a1, "nom")) } начинает беспорядочно размахивать конечностями!
