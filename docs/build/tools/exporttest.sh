#!/bin/bash
export DOTNET_ROOT=/home/claude/tools/dotnet PATH=/home/claude/tools/dotnet:$PATH DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
G=/home/claude/tools/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64
T=$HOME/.local/share/godot/export_templates/4.8.stable.mono
if [ ! -d "$T" ]; then mkdir -p "$T" && cd /home/claude/tools && curl -sSL -m 900 -o tpl.tpz https://github.com/godotengine/godot/releases/download/4.8-stable/Godot_v4.8-stable_mono_export_templates.tpz && unzip -qo tpl.tpz -d tpl && mv tpl/templates/* "$T"/ && rm -rf tpl tpl.tpz; fi
ls "$T" | grep -i windows | head
rm -rf /home/claude/et && mkdir -p /home/claude/et/out && cd /home/claude/et
cat > project.godot <<'P'
config_version=5
[application]
config/name="et"
run/main_scene="res://m.tscn"
config/features=PackedStringArray("4.8", "C#", "Forward Plus")
[dotnet]
project/assembly_name="et"
P
cat > et.csproj <<'P'
<Project Sdk="Godot.NET.Sdk/4.8.0"><PropertyGroup><TargetFramework>net10.0</TargetFramework><EnableDynamicLoading>true</EnableDynamicLoading></PropertyGroup></Project>
P
cat > M.cs <<'P'
using Godot;
public partial class M : Node { public override void _Ready() { GD.Print("CSHARP_OK ", System.Environment.Version); GetTree().Quit(); } }
P
printf '[gd_scene load_steps=2 format=3]\n[ext_resource type="Script" path="res://M.cs" id="1"]\n[node name="M" type="Node"]\nscript = ExtResource("1")\n' > m.tscn
cat > export_presets.cfg <<'P'
[preset.0]
name="Windows"
platform="Windows Desktop"
runnable=true
export_filter="all_resources"
export_path="out/et.exe"
[preset.0.options]
binary_format/architecture="x86_64"
binary_format/embed_pck=false
P
dotnet build -v q 2>&1 | tail -3
timeout 200 "$G" --headless --path . --import 2>&1 | tail -2
timeout 60 "$G" --headless --path . 2>&1 | grep -E 'CSHARP_OK|ERROR' | head
timeout 400 "$G" --headless --path . --export-release Windows out/et.exe 2>&1 | grep -iE 'error|warn|savepack|done' | tail -6
ls -la out | head; file out/et.exe
echo EXPORTTEST_DONE
