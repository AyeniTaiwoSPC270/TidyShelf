"""Rebuilds Resources/Strings.resx (English) from the text used in the code. Run from the repository root."""
import glob, re
from xml.sax.saxutils import escape, quoteattr

literal = re.compile(r'L\.[TF]\("((?:[^"\\]|\\.)*)"[,)]')
keys = []
for path in sorted(glob.glob('src/Tidyshelf.App/**/*.cs', recursive=True)):
    if '/obj/' not in path.replace('\\', '/'):
        keys += [m.replace('\\"', '"').replace('\\n', '\n').replace('\\\\', '\\') for m in literal.findall(open(path, encoding='utf-8-sig').read())]
for path in sorted(glob.glob('src/Tidyshelf.Core/**/*.cs', recursive=True)):
    if '/obj/' not in path.replace('\\', '/'):
        text = open(path, encoding='utf-8-sig').read()
        keys += re.findall(r'Exception\("([^"]+)"\)', text)
        if path.endswith(('Weather.cs', 'TaskbarSupport.cs', 'OpenAiClient.cs', 'PetActions.cs', 'ItemTypes.cs')):
            keys += [s for s in re.findall(r'"([A-Z][^"{}$|]*)"', text) if ' ' in s or s.isalpha()]

header = '''<?xml version="1.0" encoding="utf-8"?>
<root>
  <resheader name="resmimetype"><value>text/microsoft-resx</value></resheader>
  <resheader name="version"><value>2.0</value></resheader>
  <resheader name="reader"><value>System.Resources.ResXResourceReader, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value></resheader>
  <resheader name="writer"><value>System.Resources.ResXResourceWriter, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value></resheader>
'''
out = header + ''.join(
    f'  <data name={quoteattr(k, {chr(10): "&#10;"})} xml:space="preserve"><value>{escape(k)}</value></data>\n'
    for k in dict.fromkeys(keys) if k) + '</root>\n'
open('src/Tidyshelf.App/Resources/Strings.resx', 'w', encoding='utf-8').write(out)
print(len(set(keys)), 'strings')
