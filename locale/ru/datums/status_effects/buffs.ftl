# machine draft
grace-protects-you-from-the-stun = Благодать { CASE($a1, "gen") } защищает вас от оглушения!
# machine draft
death-is-not-your-end-the-wish = Смерть - не ваш конец! Энергия Исполнителя желаний наполняет вас, и вы начинаете подниматься...
# machine draft
appears-to-wake-from-the-dead-having = { CAPITALIZE(CASE($a1, "nom")) }, кажется, пробуждается из мёртвых, исцелив все раны!
# machine draft
you-have-regenerated = Вы регенерировали.
# machine draft
your-muscles-are-exhausted-might-be-a = Ваши мышцы истощены! Может быть, неплохо бы поспать...
# machine draft
you-feel-your-revolutionary-spirit-surgi = Вы чувствуете, как поднимается ваш революционный дух! Кажется, ничто, что бросят в вас угнетатели, не ранит вашу гордость!
# machine draft
you-feel-your-surge-of-revolutionary-zea = Вы чувствуете, как ваш революционный пыл угасает. Вы надеетесь, что вам не прострелят ногу...
# machine draft
rip-and-tear = РВИ И ТЕРЗАЙ
# machine draft
kill-kill-kill-you-have-no-allies = УБИВАЙТЕ, УБИВАЙТЕ, УБИВАЙТЕ! У ВАС БОЛЬШЕ НЕТ СОЮЗНИКОВ, НИ ТОВАРИЩЕЙ ПО КОМАНДЕ, НИ ПРИСЯГ! УБЕЙТЕ ИХ ВСЕХ!
# machine draft
your-bloodlust-seeps-back-into-the-bog = Ваша кровожадность возвращается в трясину подсознания, и вы вновь обретаете самоконтроль.
# machine draft
seem-to-have-an-aura-of-healing = { CAPITALIZE(CASE($a1, "nom")) } словно окружён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } аурой исцеления и готовности помочь.
# machine draft
the-rod-of-asclepius-suddenly-grows-back = Жезл Асклепия внезапно отрастает обратно из вашей руки!
# machine draft
asclepiuss-snake = Змея Асклепия
# machine draft
a-mystical-snake-previously-trapped-upon = Мистическая змея, ранее запертая на жезле Асклепия, теперь освобождённая от своего бремени. В отличие от обычной змеи, её укусы содержат химикаты с незначительными целебными свойствами.
# machine draft
health-buffed = здоровье усилено
# machine draft
you-dont-feel-any-healthier = Вы не чувствуете себя здоровее.
# machine draft
your-arm-suddenly-grows-back-with-the = Ваша рука внезапно отрастает вместе с Жезлом Асклепия!
# machine draft
s-soul-is-absorbed-into-the-rod = Душа { CASE($a1, "gen") } поглощается жезлом, освобождая прежнюю змею от службы.
# machine draft
you-feel-healthy-like-if-your-body = Вы чувствуете себя здоровее, будто ваше тело стало чуть крепче, чем мгновение назад.
# machine draft
you-feel-fast = Вы ощущаете прилив скорости!
# machine draft
you-slow-down = Вы замедляетесь.
# machine draft
grace = { $a1 ->
        [Her] Её
       *[His] Его
    } Милость
    .gen = { $a1 ->
        [Her] Её
       *[His] Его
    } Милости
    .dat = { $a1 ->
        [Her] Её
       *[His] Его
    } Милости
    .acc = { $a1 ->
        [Her] Её
       *[His] Его
    } Милость
    .ins = { $a1 ->
        [Her] Её
       *[His] Его
    } Милостью
    .pre = { $a1 ->
        [Her] Её
       *[His] Его
    } Милости
    .gender = female
# machine draft
grace-hungers-and-you-must-feed = { $a1 ->
        [Her] Её
       *[His] Его
    } Милость голодает, и вы должны накормить { $a2 ->
        [Her] Её
       *[Him] Его
    }.
