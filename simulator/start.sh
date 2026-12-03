#!/bin/sh
# Starts ab_server as a ControlLogix with the tags the sample uses.
# Extra arguments are passed through, for example: --delay=200

tags="--tag=Count:DINT[1] --tag=Speed:REAL[1] --tag=Flags:DINT[1] --tag=Name:STRING[1] --tag=Data:DINT[100]"

# One hundred separate DINT tags: Tag1 ... Tag100
i=1
while [ "$i" -le 100 ]; do
    tags="$tags --tag=Tag$i:DINT[1]"
    i=$((i + 1))
done

exec ab_server --plc=ControlLogix --path=1,0 $tags "$@"
