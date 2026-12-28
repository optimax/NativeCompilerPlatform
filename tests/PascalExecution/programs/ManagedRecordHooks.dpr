program ManagedRecordHooks;
{ Managed records through their structs' value hooks (TO-DO-PAS "Native Pascal: Managed Records Through Value Hooks";
  Documents\architecture\generics-v1-draft.md, sections 12.3 and 12.11, item 4): each kind of managed record as a dynamic
  array's element, which the arrays' helpers begin, assign and end through the value hooks its struct names (their
  templates' ValueHook under TypeFact): a record of Initialize alone, of Finalize alone, of Assign alone, of all three, a
  record of no operator whose fields are managed records (with an Assign among them, and without), a record whose own
  Assign stands for its managed field's, and a static array of managed records, as a generic method's type argument;
  through SetLength of an array that nothing else holds and of a shared one, Copy, + of two arrays, + to an array that
  nothing else holds, Insert and Delete, the arrays released. Each line is what the operators did, I for Initialize, F
  for Finalize and A for Assign, the record's serial number after it, dcc64 37.0's at -O0 and -O2 (TO-DO-PAS "Native
  Pascal: A Dynamic Array of Managed Records Grown, Copied or Joined as dcc64"): a new array's kept, copied or joined
  elements assigned without being initialized, its added ones initialized after them ("shared, grown", "copied",
  "joined"), C's old elements finalized before C := A + B joins into it ("joined"), and an array that nothing else holds
  appended to, inserted into and deleted from in place, its elements moved by Assign ("appended", "inserted",
  "deleted"). The samples' fields that no operator sets are set, which dcc64 leaves as the stack has them. }
uses
  System.SysUtils;

var
  Log: string;
  Serial: Integer;

procedure Note(const S: string);
begin
  Log := Log + ' ' + S;
end;

type
  TInit = record
    N: Integer;
    class operator Initialize(out R: TInit);
  end;

  TFinal = record
    N: Integer;
    S: string;
    class operator Finalize(var R: TFinal);
  end;

  TAssign = record
    N: Integer;
    class operator Assign(var Dest: TAssign; const [ref] Src: TAssign);
  end;

  TAll = record
    N: Integer;
    S: string;
    class operator Initialize(out R: TAll);
    class operator Finalize(var R: TAll);
    class operator Assign(var Dest: TAll; const [ref] Src: TAll);
  end;

  TFields = record
    A: TAll;
    K: Integer;
    B: TAssign;
  end;

  TPlain = record
    I: TInit;
    F: TFinal;
  end;

  TOwn = record
    Inner: TAll;
    class operator Assign(var Dest: TOwn; const [ref] Src: TOwn);
  end;

  TTwo = array[0..1] of TAll;

  TRun = class
    class procedure Exercise<T>(const Name: string; const Sample: T);
  end;

class operator TInit.Initialize(out R: TInit);
begin
  Inc(Serial);
  R.N := Serial;
  Note('I' + IntToStr(R.N));
end;

class operator TFinal.Finalize(var R: TFinal);
begin
  Note('F' + IntToStr(R.N) + R.S);
end;

class operator TAssign.Assign(var Dest: TAssign; const [ref] Src: TAssign);
begin
  Note('A' + IntToStr(Dest.N) + '=' + IntToStr(Src.N));
  Dest.N := Src.N + 100;
end;

class operator TAll.Initialize(out R: TAll);
begin
  Inc(Serial);
  R.N := Serial;
  R.S := '';
  Note('I' + IntToStr(R.N));
end;

class operator TAll.Finalize(var R: TAll);
begin
  Note('F' + IntToStr(R.N));
end;

class operator TAll.Assign(var Dest: TAll; const [ref] Src: TAll);
begin
  Note('A' + IntToStr(Dest.N) + '=' + IntToStr(Src.N));
  Dest.S := Src.S;
end;

class operator TOwn.Assign(var Dest: TOwn; const [ref] Src: TOwn);
begin
  Note('own' + IntToStr(Dest.Inner.N) + '=' + IntToStr(Src.Inner.N));
end;

procedure Line(const What: string);
begin
  WriteLn(What, ':', Log);
  Log := '';
end;

class procedure TRun.Exercise<T>(const Name: string; const Sample: T);
var
  A, B, C: TArray<T>;
begin
  SetLength(A, 2);
  Line(Name + ' made');
  B := A;
  SetLength(A, 3);
  Line('  shared, grown');
  SetLength(B, 1);
  Line('  unshared, shrunk');
  SetLength(B, 2);
  Line('  unshared, grown');
  C := Copy(A, 1, 2);
  Line('  copied');
  C := A + B;
  Line('  joined');
  A := A + B;
  Line('  appended');
  Insert(Sample, A, 1);
  Line('  inserted');
  Delete(A, 0, 1);
  Line('  deleted');
  A := nil;
  B := nil;
  C := nil;
  Line('  released');
end;

procedure Run;
var
  I: TInit;
  F: TFinal;
  S: TAssign;
  L: TAll;
  D: TFields;
  P: TPlain;
  O: TOwn;
  W: TTwo;
begin
  Line('samples');
  F.N := 50;
  F.S := 's';
  S.N := 60;
  D.B.N := 0;
  P.F.N := 0;
  TRun.Exercise<TInit>('initialize', I);
  TRun.Exercise<TFinal>('finalize', F);
  TRun.Exercise<TAssign>('assign', S);
  TRun.Exercise<TAll>('all', L);
  TRun.Exercise<TFields>('fields', D);
  TRun.Exercise<TPlain>('plain', P);
  TRun.Exercise<TOwn>('own', O);
  TRun.Exercise<TTwo>('static', W);
end;

begin
  Run;
  Line('samples ended');
end.

(* Output:
samples: I1 I2 I3 I4 I5 I6 I7
initialize made: I8 I9
  shared, grown: I10
  unshared, shrunk:
  unshared, grown: I11
  copied:
  joined: I12 I13
  appended: I14 I15
  inserted: I16
  deleted:
  released:
finalize made:
  shared, grown:
  unshared, shrunk: F0
  unshared, grown:
  copied:
  joined: F0 F0
  appended:
  inserted:
  deleted: F0
  released: F50s F0 F0 F0 F0 F0 F0 F0 F0 F0 F0 F0
assign made:
  shared, grown: A0=0 A0=0
  unshared, shrunk:
  unshared, grown:
  copied: A0=100 A0=0
  joined: A0=100 A0=100 A0=0 A0=0 A0=0
  appended: A0=0 A0=0
  inserted: A0=100 A100=100 A100=0 A0=100 A100=60
  deleted: A100=160 A160=200 A200=100 A100=200 A200=200
  released:
all made: I17 I18
  shared, grown: A0=17 A0=18 I19
  unshared, shrunk: F18
  unshared, grown: I20
  copied: A0=0 A0=19
  joined: F0 F0 A0=0 A0=0 A0=19 I21 I22 A21=17 A22=20
  appended: I23 I24 A23=17 A24=20
  inserted: I25 A25=24 A24=23 A23=19 A19=0 A0=2
  deleted: A0=0 A0=19 A19=23 A23=24 A24=25 F25
  released: F0 F0 F19 F23 F24 F17 F20 F0 F0 F0 F21 F22
fields made: I26 I27
  shared, grown: A0=26 A0=0 A0=27 A0=0 I28
  unshared, shrunk: F27
  unshared, grown: I29
  copied: A0=0 A0=100 A0=28 A0=0
  joined: F0 F0 A0=0 A0=100 A0=0 A0=100 A0=28 A0=0 I30 I31 A30=26 A0=0 A31=29 A0=0
  appended: I32 I33 A32=26 A0=0 A33=29 A0=0
  inserted: I34 A34=33 A0=100 A33=32 A100=100 A32=28 A100=0 A28=0 A0=100 A0=3 A100=0
  deleted: A0=0 A100=100 A0=28 A100=200 A28=32 A200=100 A32=33 A100=200 A33=34 A200=200 F34
  released: F0 F0 F28 F32 F33 F26 F29 F0 F0 F0 F30 F31
plain made: I35 I36
  shared, grown: I37
  unshared, shrunk: F0
  unshared, grown: I38
  copied:
  joined: F0 F0 I39 I40
  appended: I41 I42
  inserted: I43
  deleted: F0
  released: F0 F0 F0 F0 F0 F0 F0 F0 F0 F0 F0 F0
own made: I44 I45
  shared, grown: own0=44 own0=45 I46
  unshared, shrunk: F45
  unshared, grown: I47
  copied: own0=0 own0=46
  joined: F0 F0 own0=0 own0=0 own0=46 I48 I49 own48=44 own49=47
  appended: I50 I51 own50=44 own51=47
  inserted: I52 own52=51 own51=50 own50=46 own46=0 own0=5
  deleted: own0=0 own0=46 own46=50 own50=51 own51=52 F52
  released: F0 F0 F46 F50 F51 F44 F47 F0 F0 F0 F48 F49
static made: I53 I54 I55 I56
  shared, grown: A0=53 A0=54 A0=55 A0=56 I57 I58
  unshared, shrunk: F55 F56
  unshared, grown: I59 I60
  copied: A0=0 A0=0 A0=57 A0=58
  joined: F0 F0 F0 F0 A0=0 A0=0 A0=0 A0=0 A0=57 A0=58 I61 I62 I63 I64 A61=53 A62=54 A63=59 A64=60
  appended: I65 I66 I67 I68 A65=53 A66=54 A67=59 A68=60
  inserted: I69 I70 A69=67 A70=68 A67=65 A68=66 A65=57 A66=58 A57=0 A58=0 A0=6 A0=7
  deleted: A0=0 A0=0 A0=57 A0=58 A57=65 A58=66 A65=67 A66=68 A67=69 A68=70 F69 F70
  released: F0 F0 F0 F0 F57 F58 F65 F66 F67 F68 F53 F54 F59 F60 F0 F0 F0 F0 F0 F0 F61 F62 F63 F64
samples ended: F6 F7 F5 F0 F3 F2 F50s
*)
