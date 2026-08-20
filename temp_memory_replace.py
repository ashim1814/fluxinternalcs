from pathlib import Path
root = Path(r"Z:\Aero CS V3.1\AotForms")
for p in root.glob('*.cs'):
    if p.name in {'InternalMemory.cs'}:
        continue
    text = p.read_text(encoding='utf-8')
    new = text.replace('InternalMemory.Read', 'SocketMemory.Read')
    new = new.replace('InternalMemory.Write', 'SocketMemory.Write')
    new = new.replace('InternalMemory.ReadString', 'SocketMemory.ReadString')
    if new != text:
        p.write_text(new, encoding='utf-8')
        print(f'updated {p.name}')
