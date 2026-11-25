#!/bin/sh
# SFTPGo keyboard-interactive hook for user bob: two rounds, one prompt each.
# (C curl/libssh2 only answers a round that has exactly ONE prompt; it sends empty answers to multi-prompt rounds.)
echo '{"instruction":"step 1","questions":["Password: "],"echos":[false],"check_password":0}'
read -r a1
echo '{"instruction":"step 2","questions":["Verification code: "],"echos":[false],"check_password":0}'
read -r a2
printf 'a1=[%s] a2=[%s]\n' "$a1" "$a2" >> /tmp/kbd.log
if [ "$a1" = "bob" ] && [ "$a2" = "bob" ]; then echo '{"auth_result":1}'; else echo '{"auth_result":-1}'; fi
