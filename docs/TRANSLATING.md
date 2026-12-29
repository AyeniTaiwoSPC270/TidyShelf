# Translating

`src/Tidyshelf.App/Resources/Strings.resx` holds the English text; the key is the English
wording. To add a language, copy it to `Strings.<code>.resx` (for example `Strings.fr.resx`)
and translate the values. Tests fail if a key is missing. Have a speaker of the language
review it before it is included.

After adding or changing interface text, run `python3 tools/make_strings.py`.
