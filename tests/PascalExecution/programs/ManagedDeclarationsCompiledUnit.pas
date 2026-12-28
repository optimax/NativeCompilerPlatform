unit ManagedDeclarationsCompiledUnit;

{ The unit of ManagedDeclarationsCompiled: a custom managed record, an old-style object holding it, a variable of the object
  given a value in the interface and in the implementation, a typed constant of it, a thread variable of a record whose only
  management operator is Assign, and an inline constant of the managed record in a routine (TO-DO-PAS "Native Pascal: What
  dcc64 Compiles of a Custom Managed Record's Declarations, Compiled"). }

interface

type
  TTraced = record
    V: Integer;
    class operator Initialize(out Dest: TTraced);
    class operator Finalize(var Dest: TTraced);
    class operator Assign(var Dest: TTraced; const [ref] Src: TTraced);
  end;

  TPlain = object
    S: string;
    R: TTraced;
    N: Integer;
  end;

  TCopied = record
    V: Integer;
    S: string;
    class operator Assign(var Dest: TCopied; const [ref] Src: TCopied);
  end;

var
  UnitObject: TPlain = (S: 'unit'; R: (V: 40); N: 41);

const
  UnitConstant: TPlain = (S: 'constant'; R: (V: 42); N: 43);

threadvar
  UnitCopied: TCopied;

procedure ShowUnit(const Title: string);
procedure UnitInline;

implementation

uses
  System.SysUtils;

class operator TTraced.Initialize(out Dest: TTraced);
begin
  WriteLn('  Initialize ', Dest.V);
  Dest.V := Dest.V + 100;
end;

class operator TTraced.Finalize(var Dest: TTraced);
begin
  WriteLn('  Finalize ', Dest.V);
end;

class operator TTraced.Assign(var Dest: TTraced; const [ref] Src: TTraced);
begin
  WriteLn('  Assign ', Dest.V, ' <- ', Src.V);
  Dest.V := Src.V;
end;

class operator TCopied.Assign(var Dest: TCopied; const [ref] Src: TCopied);
begin
  WriteLn('  Copied ', Src.V);
  Dest.V := Src.V + 1000;
  Dest.S := Src.S;
end;

var
  HiddenObject: TPlain = (S: 'hidden'; R: (V: 50); N: 51);

procedure ShowUnit(const Title: string);
begin
  WriteLn(Title, ': UnitObject [', UnitObject.S, '] ', UnitObject.R.V, ' ', UnitObject.N, ', UnitConstant [', UnitConstant.S, '] ',
    UnitConstant.R.V, ' ', UnitConstant.N, ', HiddenObject [', HiddenObject.S, '] ', HiddenObject.R.V, ' ', HiddenObject.N,
    ', UnitCopied ', UnitCopied.V, ' [', UnitCopied.S, ']');
end;

procedure UnitInline;
begin
  WriteLn('unit inline');
  const L: TCopied = UnitCopied;
  WriteLn('L ', L.V, ' [', L.S, ']');
end;

initialization
  WriteLn('unit initialization');
finalization
  WriteLn('unit finalization');
end.
