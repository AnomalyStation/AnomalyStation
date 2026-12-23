# machine draft
you-hear-a-strange-robotic-voice-in = <i>Вы слышите странный роботизированный голос в своей голове...</i> "{ $a1 }"
# machine draft
has-died-at = <b>{ $a1 }</b> умер{ GENDER($a1) ->
       *[male] {""}
        [female] ла
        [neuter] ло
        [plural] ли
    } в <b>{ $a2 }</b>.
# machine draft
deathrattle-needs-configuration = предсмертный хрип требует настройки!
