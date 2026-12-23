# machine draft
slips-out-of-the-spacetime-in-pain = { CAPITALIZE(CASE($a1, "nom")) } выскальзывает из пространства-времени от боли!
# machine draft
swallows-whole-it-looks-like-theyre-tryi = { CAPITALIZE(CASE($a1, "nom")) } глотает { CASE($a2, "acc") } целиком! Похоже, они пытаются покончить с собой!
# machine draft
teleports-as-jostles-inside-of = { CAPITALIZE(CASE($a1, "nom")) } телепортируется, пока { CASE($a2, "nom") } дёргается внутри { GENDER($a3) ->
        [female] неё
        [plural] них
       *[other] него
    }!
# machine draft
bites-directly-into-and-squirms-away-fro = { CAPITALIZE(CASE($a1, "nom")) } вгрызается прямо в { CASE($a2, "acc") } и вырывается из { WORD($a3) } хватки!
# machine draft
sinks-its-fangs-into-you = { CAPITALIZE(CASE($a1, "nom")) } впивается в вас клыками!!
# machine draft
thrashes-against-s-grasp = { CAPITALIZE(CASE($a1, "nom")) } бьётся в хватке { CASE($a2, "gen") }!
# machine draft
flinches-away-from = { CAPITALIZE(CASE($a1, "nom")) } отшатывается от { CASE($a2, "gen") }!
# machine draft
seems-uncomfortable-in-s-grasp = { CAPITALIZE(CASE($a1, "nom")) }, похоже, неуютно в хватке { CASE($a2, "gen") }.
# machine draft
tries-to-pet-but-it-sinks-its = { CAPITALIZE(CASE($a1, "nom")) } пытается погладить { CASE($a2, "acc") }, но { GENDER($a2) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } вонзает клыки в { $a3 } руку!
# machine draft
you-try-to-pet-but-it-sinks = Вы пытаетесь погладить { CASE($a1, "acc") }, но { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } вонзает клыки в вашу руку!
# machine draft
s-suddenly-sprout-stalks-and-turn-into = { CAPITALIZE(CASE($a2, "nom")) } { CASE($a1, "gen") } внезапно { GENDER($a2) ->
        [male] пускает стебли и превращается
        [female] пускает стебли и превращается
        [neuter] пускает стебли и превращается
       *[other] пускают стебли и превращаются
    } в { CASE($a3, "acc") }!
# machine draft
eye-holes = прорези для глаз
# machine draft
rapidly-turn-to-dust = { CAPITALIZE(CASE($a1, "nom")) } быстро превращается в пыль.
# machine draft
flattens-like-a-pancake-as-lands-on = { CAPITALIZE(CASE($a1, "nom")) } сплющивается как блин, когда { CAPITALIZE(CASE($a2, "nom")) } приземляется сверху!
# machine draft
chokes-and-dies-wait-from-the-fish = { CAPITALIZE(CASE($a1, "nom")) } давится и умирает! (Постойте, от рыбы или от нехватки воздуха?)
# machine draft
s-skin-turns-into-quartz-upon-contact = Кожа { CASE($a1, "gen") } превращается в кварц при контакте с кислородом в воздухе!'
# machine draft
sticks-arm-deep-into-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } засовывает руку глубоко в { CASE($a3, "acc") }! Похоже, это попытка принести себя ему в жертву!
# machine draft
is-absorbed-into = { CAPITALIZE(CASE($a1, "nom")) } поглощается { CASE($a2, "ins") }!
# machine draft
puts-against-their-lips-but-is-already = { CAPITALIZE(CASE($a1, "nom")) } подносит { CASE($a2, "acc") } к губам, но { CASE($a3, "nom") } уже полон{ GENDER($a3) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
say-something = Скажите что-нибудь!
# machine draft
what-are-your-last-words = Каковы ваши последние слова?
# machine draft
dies-from-shame = { CAPITALIZE(CASE($a1, "nom")) } умирает от стыда!
# machine draft
you-resist-the-psychic-wail = Вы сопротивляетесь психическому вою!
# machine draft
s-wail-kills-fish-nearby = Вопль { CASE($a1, "gen") } убивает рыбу рядом: { $a2 }!
# machine draft
is-too-dense-to-twist-apart-with = { CAPITALIZE(CASE($a1, "nom")) } слишком плотный, чтобы разделить его одной рукой.
# machine draft
pronoun-they-pronoun-have-weird-deep-roo = %PRONOUN_They %PRONOUN_have странные глубоко засевшие обсидиановые трубки, торчащие там, где должны быть уши.
# machine draft
ears-to-shove-into = { CAPITALIZE(CASE($a1, "nom")) } ушей, чтобы засунуть { CASE($a2, "acc") }!
# machine draft
you-dont-have = У вас нет
# machine draft
you-start-shoving-into-ears-probably-a = Вы начинаете запихивать { CASE($a1, "acc") } { $a2 ->
        [your] себе в уши
       *[other] в уши ({ $a2 })
    }. Наверное, плохая идея.
# BandaStation: code/datums/wounds/burns.dm
your = вас
# machine draft
as-youre-shoving-them-in-the-take = Пока вы засовываете их, { CASE($a1, "nom") } обретают собственную жизнь и грубо вползают прямо в уши, полностью занимая их место и калеча { CASE($a4, "acc") }!
# machine draft
you-dont-feel-that-much-different-this = На этот раз вы не чувствуете особой разницы. Похоже, ваш мозг привык к эффекту { CASE($a1, "gen") }.
# machine draft
you-feel-like-youve-been-given-the = Вы чувствуете, будто вам дали первую половинку космической головоломки!
# machine draft
you-feel-like-youve-been-given-the-2 = Вы чувствуете, будто вам дали вторую половинку космической головоломки!
# machine draft
you-feel-like-youve-been-given-both = Вы чувствуете, будто вам дали обе половинки космической головоломки!
# machine draft
so-thats-what-they-said-to-you = Так вот что <i>они</i> вам тогда сказали...
# machine draft
you-feel-significantly-more-mundane = Вы чувствуете себя значительно более обыденно.
# machine draft
your-pop-as-they-protect-your-mind = Ваши { CAPITALIZE(CASE($a1, "nom")) } лопаются, защищая ваш разум от психических явлений!
# machine draft
your-suddenly-burst-apart = Ваш { $a1 } вдруг разлетается на части!
# machine draft
puts-against-their-lips-but-s-psychic = { CAPITALIZE(CASE($a1, "nom")) } подносит { CASE($a2, "acc") } к губам, но психический отпечаток { CASE($a3, "gen") } всасывает { GENDER($a1) ->
        [female] её
        [plural] их
       *[other] его
    } внутрь!
# machine draft
puts-against-their-lips-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } подносит { CASE($a2, "acc") } к губам! Похоже, сейчас прозвучат какие-то слова!
# machine draft
you-start-pulling-and-twisting-trying-to = Вы начинаете тянуть и выкручивать { CASE($a1, "acc") }, пытаясь разделить пополам...
# machine draft
err-umm-uhh-erm = Э-э, м-м... э... эм...
# machine draft
wails = завывает!
