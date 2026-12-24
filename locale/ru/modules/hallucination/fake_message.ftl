# machine draft
you-feel-a-tiny-prick = Вы чувствуете лёгкий укол!
# machine draft
puts-the-into = { CAPITALIZE(CASE($a1, "nom")) } кладёт { CASE($a2, "acc") } в { CASE($a3, "acc") }.
# machine draft
text = { WORD($a1) } { $a2 ->
        [sneezes] чихает
       *[coughs] кашляет
    }.
# machine draft
you-hear-something-squeezing-through-the = Вы слышите, как что-то протискивается по вентиляции...
# machine draft
your-itches = { $a1 ->
        [arm] У вас чешется рука.
        [leg] У вас чешется нога.
        [back] У вас чешется спина.
       *[head] У вас чешется голова.
    }
# machine draft
you-feel = { $a1 ->
        [hot] Вам жарко.
        [cold] Вам холодно.
        [dry] Вы чувствуете сухость.
        [wet] Вы чувствуете сырость.
        [woozy] У вас кружится голова.
       *[faint] Вы чувствуете слабость.
    }
# machine draft
your-stomach-rumbles = У вас урчит в животе.
# machine draft
your-head-hurts = У вас болит голова.
# machine draft
you-hear-a-faint-buzz-in-your = Вы слышите слабое жужжание в голове.
# machine draft
behind-you = Сзади.
# machine draft
you-hear-a-faint-laughter = Вы слышите тихий смех.
# machine draft
you-hear-skittering-on-the-ceiling = Вы слышите, как кто-то шуршит по потолку.
# machine draft
you-see-an-inhumanly-tall-silhouette-mov = Вы видите вдалеке движущийся силуэт нечеловечески высокого роста.
# machine draft
text-2 = { WORD($a1) }
