#!/bin/bash
set -x
cd /home/claude/tools
curl -sSL -m 600 -o godot.zip https://github.com/godotengine/godot/releases/download/4.8-stable/Godot_v4.8-stable_mono_linux_x86_64.zip && mkdir -p godot && (cd godot && unzip -qo ../godot.zip) && ls godot
curl -sSL -m 60 -o dotnet-install.sh https://dot.net/v1/dotnet-install.sh || curl -sSL -m 60 -o dotnet-install.sh https://builds.dotnet.microsoft.com/dotnet/scripts/v1/dotnet-install.sh
head -3 dotnet-install.sh
bash dotnet-install.sh --channel 10.0 --install-dir /home/claude/tools/dotnet
/home/claude/tools/dotnet/dotnet --version
python3 -m venv /home/claude/tools/bpyenv && /home/claude/tools/bpyenv/bin/pip install -q bpy==5.3.1 numpy pillow
/home/claude/tools/bpyenv/bin/python -c "import bpy; print('bpy', bpy.app.version_string)"
(sudo -n true 2>/dev/null && S=sudo || S=; $S apt-get update -qq; $S apt-get install -y -qq mesa-vulkan-drivers vulkan-tools libgl1-mesa-dri libegl1 libxkbcommon0 libxcursor1 libxinerama1 libxrandr2 libxi6 libasound2t64 libpulse0) 2>&1 | tail -5
vulkaninfo --summary 2>&1 | grep -iE 'deviceName|apiVersion|driverName' | head
echo SETUP_DONE
