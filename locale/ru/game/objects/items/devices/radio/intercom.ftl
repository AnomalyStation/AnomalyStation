# machine draft
use-when-nearby-to-speak-into-it = Используйте { $a1 }, находясь рядом, чтобы говорить в него.
# machine draft
its-screwed-and-secured-to-the-wall = Он <b>прикручен</b> и закреплён на стене.
# machine draft
its-unscrewed-from-the-wall-and-can = Он <i>откручен</i> от стены и может быть <b>отсоединён</b>.
# machine draft
speaking-through-this-intercom-will-anon = Разговор через этот интерком анонимизирует ваш голос.
# machine draft
its-frequency-lock-has-been-shorted = Её блокировка частоты замкнута...
# machine draft
it-has-a-frequency-lock-set-to = На нём стоит блокировка частоты { $a1 }.
# machine draft
its-keyslots-security-screws-have-been-u = Крепёжные винты его слота для ключа откручены...
# machine draft
starts-tightening-s-screws = { CAPITALIZE(CASE($a1, "nom")) } начинает затягивать винты { CASE($a2, "gen") }...
# machine draft
you-start-screwing-in = Вы начинаете вкручивать { CASE($a1, "acc") }...
# machine draft
tightens-s-screws = { CAPITALIZE(CASE($a1, "nom")) } затягивает винты { CASE($a2, "gen") }!
# machine draft
you-tighten-s-screws = Вы затягиваете винты { CASE($a1, "gen") }.
# machine draft
starts-loosening-s-screws = { CAPITALIZE(CASE($a1, "nom")) } начинает ослаблять винты { CASE($a2, "gen") }...
# machine draft
you-start-unscrewing = Вы начинаете откручивать { CASE($a1, "acc") }...
# machine draft
loosens-s-screws = { CAPITALIZE(CASE($a1, "nom")) } ослабляет винты { CASE($a2, "gen") }!
# machine draft
you-unscrew-loosening-it-from-the-wall = Вы откручиваете { CASE($a1, "acc") }, отсоединяя от стены.
# machine draft
you-need-to-unscrew-from-the-wall = Сначала нужно открутить { CASE($a1, "acc") } от стены!
# machine draft
starts-unsecuring = { CAPITALIZE(CASE($a1, "nom")) } начинает откреплять { CASE($a2, "acc") }...
# machine draft
you-start-unsecuring = Вы начинаете откреплять { CASE($a1, "acc") }...
# machine draft
unsecures = { CAPITALIZE(CASE($a1, "nom")) } открепляет { CASE($a2, "acc") }!
# machine draft
you-detach-from-the-wall = Вы отсоединяете { CASE($a1, "acc") } от стены.
# machine draft
the-screws-in-its-keyslot-are-preventing = { $a1 ->
        [stripped] Винты в слоте для ключа сорваны и не дают извлечь ключ шифрования.
       *[other] Винты в слоте для ключа туго затянуты и не дают извлечь ключ шифрования без какого-нибудь магнита.
    }
# machine draft
no-locks-to-break = нет замков для взлома!
# machine draft
cant-break-lock = { $a1 ->
        [s] не взломать замки!
       *[other] не взломать замок!
    }
# machine draft
broken = блокировка сломана
# machine draft
remove-encryption-key = Вынуть ключ шифрования
# machine draft
secure-to-wall = Закрепить на стене
# machine draft
unscrew-from-wall = Открутить от стены
# machine draft
detach-from-wall = Отсоединить от стены
