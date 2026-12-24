# BandaStation: code/modules/antagonists/traitor/contractor/syndicate_contract.dm
you-feel-strange = Вы чувствуете себя странно...
# BandaStation: code/modules/antagonists/traitor/contractor/syndicate_contract.dm
that-pod-did-something-to-you = Эта капсула что-то сделала с вами...
# BandaStation: code/modules/antagonists/traitor/contractor/syndicate_contract.dm
your-head-pounds-it-feels-like-its = Ваша голова раскалывается... Такое ощущение, что ваш череп сейчас лопнет!
# BandaStation: code/modules/antagonists/traitor/contractor/syndicate_contract.dm
your-head-pounds = Ваша голова болит...
# machine draft
a-million-voices-echo-in-your-head = Миллион голосов отдаётся в голове... <i>"Ваш разум хранил много ценных секретов - благодарим за их предоставление. Ваша ценность исчерпана, и вас вернут на вашу станцию за выкуп. Нам всегда платят, так что отправка вас обратно - вопрос времени..."</i>
# machine draft
weve-processed-the-ransom-agent-heres-yo = Мы получили выкуп, агент. Вот ваша доля — теперь ваш баланс: { $a1 } кр.
# machine draft
text = { WORD($a1) } { $a2 ->
        [stealing] кража
       *[other] { WORD($a2) }
    } { CASE($a3, "gen") } { WORD($a4) }.
