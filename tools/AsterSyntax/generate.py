#!/usr/bin/env python3
# Writes the syntax node classes (SyntaxNodes.Generated.cs) and the node kinds of SyntaxKind.cs of Aster, the Native Pascal
# parser, and of Caesar, the Native C parser, each from its Syntax.txt (TO-DO-PAS "Aster: The Syntax Tree"). With --check it
# writes nothing and returns 1 if any of the files differs from what it would write. See README.md.
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
# Each parser: its name, the folder of its syntax, and its nodes' namespace.
PARSERS = [
    ('Aster', os.path.join(ROOT, 'src', 'frontends', 'pascal', 'NativePascal.Parser', 'Syntax'), 'NativePascal.Aster.Syntax'),
    ('Caesar', os.path.join(ROOT, 'src', 'frontends', 'c', 'NativeC.Parser', 'Syntax'), 'NativeC.Caesar.Syntax'),
]
BEGIN_KINDS = '    // <nodes>'
END_KINDS = '    // </nodes>'

CSHARP_KEYWORDS = {
    'abstract', 'as', 'base', 'bool', 'break', 'byte', 'case', 'catch', 'char', 'checked', 'class', 'const', 'continue',
    'decimal', 'default', 'delegate', 'do', 'double', 'else', 'enum', 'event', 'explicit', 'extern', 'false', 'finally',
    'fixed', 'float', 'for', 'foreach', 'goto', 'if', 'implicit', 'in', 'int', 'interface', 'internal', 'is', 'lock', 'long',
    'namespace', 'new', 'null', 'object', 'operator', 'out', 'override', 'params', 'private', 'protected', 'public',
    'readonly', 'ref', 'return', 'sbyte', 'sealed', 'short', 'sizeof', 'stackalloc', 'static', 'string', 'struct', 'switch',
    'this', 'throw', 'true', 'try', 'typeof', 'uint', 'ulong', 'unchecked', 'unsafe', 'ushort', 'using', 'virtual', 'void',
    'volatile', 'while',
}
FIELD_KINDS = {'token', 'token?', 'node', 'node?', 'list', 'seplist', 'tokens'}


class Field:
    def __init__(self, kind, name, type_, doc):
        self.kind, self.name, self.type, self.doc = kind, name, type_, doc

    def csharp_type(self):
        return {
            'token': 'SyntaxToken',
            'token?': 'SyntaxToken?',
            'node': self.type,
            'node?': (self.type or '') + '?',
            'list': f'SyntaxList<{self.type}>',
            'seplist': f'SeparatedSyntaxList<{self.type}>',
            'tokens': 'SyntaxTokenList',
        }[self.kind]

    def parameter(self):
        name = self.name[0].lower() + self.name[1:]
        return '@' + name if name in CSHARP_KEYWORDS else name


class Class:
    def __init__(self, abstract, name, base, doc, line):
        self.abstract, self.name, self.base, self.doc, self.line = abstract, name, base, doc, line
        self.fields = []

    @property
    def kind(self):
        return self.name[:-len('Syntax')] if self.name.endswith('Syntax') else self.name


def split_doc(text):
    if ' -- ' in text:
        head, doc = text.split(' -- ', 1)
        return head.strip(), doc.strip()
    return text.strip(), ''


def parse(path):
    classes = []
    with open(path, encoding='utf-8') as f:
        for number, raw in enumerate(f, 1):
            line = raw.rstrip('\r\n')
            if not line.strip() or line.lstrip().startswith('#'):
                continue
            text, doc = split_doc(line)
            words = text.split()
            if not line.startswith(' '):
                if len(words) != 4 or words[0] not in ('abstract', 'node') or words[2] != ':':
                    sys.exit(f'{path}({number}): expected "abstract|node Name : Base": {line}')
                classes.append(Class(words[0] == 'abstract', words[1], words[3], doc, number))
                continue
            if not classes or classes[-1].abstract:
                sys.exit(f'{path}({number}): a field outside a node: {line}')
            kind = words[0]
            if kind not in FIELD_KINDS:
                sys.exit(f'{path}({number}): unknown field kind {kind}')
            needs_type = kind in ('node', 'node?', 'list', 'seplist')
            if len(words) != (3 if needs_type else 2):
                sys.exit(f'{path}({number}): expected "{kind} Name{" Type" if needs_type else ""}": {line}')
            classes[-1].fields.append(Field(kind, words[1], words[2] if needs_type else None, doc))
    return classes


def check(classes):
    names = {c.name for c in classes}
    abstract = {c.name for c in classes if c.abstract} | {'SyntaxNode'}
    for c in classes:
        if c.base not in abstract:
            sys.exit(f'Syntax.txt({c.line}): {c.name} derives from {c.base}, which is no abstract class of the file')
        if not c.name.endswith('Syntax'):
            sys.exit(f'Syntax.txt({c.line}): {c.name} does not end in Syntax')
        seen = set()
        for field in c.fields:
            if field.name in seen:
                sys.exit(f'Syntax.txt({c.line}): {c.name} has two fields {field.name}')
            seen.add(field.name)
            if field.type is not None and field.type not in names:
                sys.exit(f'Syntax.txt({c.line}): {c.name}.{field.name} names the unknown type {field.type}')


def xml(text):
    return text.replace('&', '&amp;').replace('<', '&lt;').replace('>', '&gt;')


def nodes_source(classes, name, namespace):
    out = []
    w = out.append
    w('// <auto-generated/>')
    w(f'// {name}\'s syntax nodes, written by tools/AsterSyntax/generate.py from Syntax.txt (TO-DO-PAS "Aster: The Syntax Tree").')
    w('// Do not edit: change Syntax.txt and run the tool.')
    w('#nullable enable')
    w('')
    w(f'namespace {namespace};')
    for c in classes:
        w('')
        if c.doc:
            w(f'/// <summary>{xml(c.doc)}</summary>')
        if c.abstract:
            w(f'public abstract partial class {c.name} : {c.base}')
            w('{')
            w(f'    protected {c.name}(SyntaxKind kind, object?[] slots)')
            w('        : base(kind, slots)')
            w('    {')
            w('    }')
            w('}')
            continue
        w(f'public sealed partial class {c.name} : {c.base}')
        w('{')
        parameters = ', '.join(f'{f.csharp_type()} {f.parameter()}' for f in c.fields)
        w(f'    public {c.name}({parameters})')
        if c.fields:
            slots = ', '.join(f.parameter() for f in c.fields)
            w(f'        : base(SyntaxKind.{c.kind}, new object?[] {{ {slots} }})')
        else:
            w(f'        : base(SyntaxKind.{c.kind}, new object?[0])')
        w('    {')
        w('    }')
        for index, f in enumerate(c.fields):
            w('')
            if f.doc:
                w(f'    /// <summary>{xml(f.doc)}</summary>')
            t = f.csharp_type()
            if t.endswith('?'):
                w(f'    public {t} {f.name} => ({t})GetSlot({index});')
            else:
                w(f'    public {t} {f.name} => ({t})GetSlot({index})!;')
        w('}')
    return '\n'.join(out) + '\n'


def kinds_source(current, classes, path):
    lines = current.replace('\r\n', '\n').split('\n')
    try:
        begin = lines.index(BEGIN_KINDS)
        end = lines.index(END_KINDS)
    except ValueError:
        sys.exit(f'{path}: the markers {BEGIN_KINDS.strip()} and {END_KINDS.strip()} are missing')
    kinds = [f'    {c.kind},' for c in classes if not c.abstract]
    return '\n'.join(lines[:begin + 1] + kinds + lines[end:])


def read(path):
    with open(path, encoding='utf-8', newline='') as f:
        return f.read()


def write(path, text, like):
    eol = '\r\n' if '\r\n' in like else '\n'
    with open(path, 'w', encoding='utf-8', newline='') as f:
        f.write(text.replace('\n', eol))


def generate(name, folder, namespace, checking):
    definitions, nodes_path, kinds_path = (os.path.join(folder, f) for f in ('Syntax.txt', 'SyntaxNodes.Generated.cs', 'SyntaxKind.cs'))
    classes = parse(definitions)
    check(classes)
    nodes = nodes_source(classes, name, namespace)
    current_kinds = read(kinds_path)
    kinds = kinds_source(current_kinds, classes, kinds_path)
    current_nodes = read(nodes_path) if os.path.exists(nodes_path) else ''
    stale = [path for path, new, old in ((nodes_path, nodes, current_nodes), (kinds_path, kinds, current_kinds))
             if new != old.replace('\r\n', '\n')]
    count = sum(1 for c in classes if not c.abstract)
    if checking:
        for path in stale:
            print(f'stale: {os.path.relpath(path, ROOT)} (run tools/AsterSyntax/generate.py)')
        print(f'AsterSyntax: {name}: {count} nodes, {len(stale)} stale files')
        return 1 if stale else 0
    write(nodes_path, nodes, current_nodes or current_kinds)
    write(kinds_path, kinds, current_kinds)
    print(f'AsterSyntax: {name}: {count} nodes written, {len(stale)} files changed')
    return 0


def main():
    checking = '--check' in sys.argv[1:]
    return max([generate(*parser, checking) for parser in PARSERS])


if __name__ == '__main__':
    sys.exit(main())
