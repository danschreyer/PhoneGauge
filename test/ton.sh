export XDG_RUNTIME_DIR=/tmp/xr; mkdir -p $XDG_RUNTIME_DIR; chmod 700 $XDG_RUNTIME_DIR
pulseaudio --kill 2>/dev/null; pulseaudio --daemonize=yes --exit-idle-time=-1 -n -L "module-native-protocol-unix" 2>&1 | tail -2; sleep 1
pactl load-module module-null-sink sink_name=raw sink_properties="device.description=RawMic"
pactl load-module module-null-sink sink_name=spk sink_properties="device.description=Lautsprecher"
pactl load-module module-null-sink sink_name=cab sink_properties="'device.description=\"CABLE Input (VB-Audio Virtual Cable)\"'"
pactl load-module module-remap-source master=raw.monitor source_name=mic channels=1 source_properties="device.description=EchtesMikrofon"
pactl load-module module-remap-source master=cab.monitor source_name=cabout source_properties="'device.description=\"CABLE Output (VB-Audio Virtual Cable)\"'"
pactl set-default-sink spk; pactl set-default-source ${1:-cabout}
sox -q -n -r 48000 -c 2 /tmp/run/sinus.wav synth 40 sine 440 gain -6; paplay -d raw /tmp/run/sinus.wav &
D=$(ls -d /tmp/wp2/drive_c/users/root/AppData/Local/A5Monitor); echo "{\"board\":$2,\"mic\":\"\",\"output\":\"\",\"vol\":80}" > $D/soundboard.json; : > $D/protokoll.txt
export WINEPREFIX=/tmp/wp2 WINEDEBUG=-all; wine_=/usr/lib/wine/wine64
$wine_ A5Monitor.exe --run --no-admin >w.log 2>&1 &
sleep 16; timeout 3 parec --latency-msec=40 -d cabout --format=s16le --rate=48000 --channels=1 > /tmp/run/aus.raw
sleep 1; pactl list source-outputs | grep -E "Source:|application.name|Mute"; pactl list sink-inputs | grep -E "Sink:|application.name|Volume"; timeout 1 parec --latency-msec=40 -d mic --format=s16le --rate=48000 --channels=1 | python3 -c "import sys,numpy as np;print(\"Mikro selbst\",np.abs(np.frombuffer(sys.stdin.buffer.read()[:90000],np.int16).astype(float)).max())"; /usr/lib/wine/wineserver64 -k; pactl list short sources; pulseaudio --kill
grep -vE "FPS|Sensor|Balken" $D/protokoll.txt | cut -c1-250; grep Mikrofon: $D/messwerte.txt
python3 - <<'P'
import numpy as np;a=np.fromfile('/tmp/run/aus.raw',np.int16).astype(float)
print('Proben',len(a),'Pegel',round(np.abs(a).max()/32768,3) if len(a) else None)
if len(a)>48000:
    b=a[-48000:];f=np.abs(np.fft.rfft(b*np.hanning(48000)));print('Ton bei',f.argmax(),'Hz, Aussetzer ms',int((np.abs(b).reshape(-1,480).max(1)<200).sum()*10))
P
