program ConstResultsReleaseOrder;
{ Results of functions given to const parameters, released in dcc64 37.0's order (TO-DO-PAS "Native Pascal: Temporaries of
  Results Given to const Parameters Released in dcc64's Order"): a custom managed record's when the statement ends, the last
  first (~d ~c), a WriteLn's after its line; an interface's and a record's holding one when the routine ends, the last made
  first; a string's, which nothing observes. Each through a plain routine, a generic routine's template (TU.Show<T> at TR and
  string, TU.ShowOne<T>, TBox<T>.Show at TR) and the frontend's instances (at an interface and a record holding one, a generic
  class's method), two calls in one statement too. The same at -O0 and -O2. The output is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TR = record
    Tag: Char;
    class operator Initialize(out Dest: TR);
    class operator Finalize(var Dest: TR);
  end;

  TNoisy = class(TInterfacedObject)
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  THeld = record
    I: IInterface;
    N: Integer;
  end;

  TU = class
    class function Show<T>(const A, B: T): Integer; static;
    class function ShowOne<T>(const A: T; N: Integer): Integer; static;
  end;

  TBox<T> = record
    V: T;
    function Show(const A, B: T): Integer;
  end;

  TGen<T> = class
    function Show(const A, B: T): Integer;
  end;

class operator TR.Initialize(out Dest: TR);
begin
  Dest.Tag := '?';
end;

class operator TR.Finalize(var Dest: TR);
begin
  Write('~', Dest.Tag, ' ');
end;

constructor TNoisy.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

destructor TNoisy.Destroy;
begin
  Write('~', Name, ' ');
  inherited;
end;

function MakeR(C: Char): TR;
begin
  Write('Make', C, ' ');
  Result.Tag := C;
end;

function MakeI(const S: string): IInterface;
begin
  Write('Make', S, ' ');
  Result := TNoisy.Create(S);
end;

function MakeH(const S: string): THeld;
begin
  Write('Make', S, ' ');
  Result.I := TNoisy.Create(S);
  Result.N := Length(S);
end;

function MakeS(const S: string): string;
begin
  Write('Make', S, ' ');
  Result := S + S;
end;

function ShowR(const A, B: TR): Integer;
begin
  Write('ShowR ');
  Result := Ord(A.Tag) - Ord(B.Tag);
end;

function ShowI(const A, B: IInterface): Integer;
begin
  Write('ShowI ');
  Result := Ord(A = B);
end;

function ShowH(const A, B: THeld): Integer;
begin
  Write('ShowH ');
  Result := A.N + B.N;
end;

function ShowS(const A, B: string): Integer;
begin
  Write('ShowS ');
  Result := Length(A) + Length(B);
end;

procedure ProcR(const A, B: TR);
begin
  Write('ProcR ');
end;

class function TU.Show<T>(const A, B: T): Integer;
begin
  Write('TU.Show ');
  Result := 4;
end;

class function TU.ShowOne<T>(const A: T; N: Integer): Integer;
begin
  Write('TU.ShowOne ');
  Result := N;
end;

function TBox<T>.Show(const A, B: T): Integer;
begin
  Write('TBox.Show ');
  Result := 2;
end;

function TGen<T>.Show(const A, B: T): Integer;
begin
  Write('TGen.Show ');
  Result := 3;
end;

function Twice(N: Integer): Integer;
begin
  Write('Twice ');
  Result := N * 2;
end;

procedure Run;
var
  N: Integer;
  BR: TBox<TR>;
  BI: TBox<IInterface>;
  GR: TGen<TR>;
  GH: TGen<THeld>;
begin
  N := ShowR(MakeR('c'), MakeR('d'));
  WriteLn('| plain R ', N);
  ProcR(MakeR('c'), MakeR('d'));
  WriteLn('| proc R');
  N := ShowI(MakeI('i'), MakeI('j'));
  WriteLn('| plain I ', N);
  N := ShowH(MakeH('h'), MakeH('k'));
  WriteLn('| plain H ', N);
  N := ShowS(MakeS('s'), MakeS('t'));
  WriteLn('| plain S ', N);
  N := TU.Show<TR>(MakeR('c'), MakeR('d'));
  WriteLn('| generic R ', N);
  N := TU.Show<IInterface>(MakeI('i'), MakeI('j'));
  WriteLn('| generic I ', N);
  N := TU.Show<THeld>(MakeH('h'), MakeH('k'));
  WriteLn('| generic H ', N);
  N := TU.Show<string>(MakeS('s'), MakeS('t'));
  WriteLn('| generic S ', N);
  N := BR.Show(MakeR('c'), MakeR('d'));
  WriteLn('| record R ', N);
  N := BI.Show(MakeI('i'), MakeI('j'));
  WriteLn('| record I ', N);
  GR := TGen<TR>.Create;
  N := GR.Show(MakeR('c'), MakeR('d'));
  WriteLn('| class R ', N);
  GR.Free;
  GH := TGen<THeld>.Create;
  N := GH.Show(MakeH('h'), MakeH('k'));
  WriteLn('| class H ', N);
  GH.Free;
  N := TU.ShowOne<TR>(MakeR('c'), Twice(1)) + TU.ShowOne<TR>(MakeR('d'), Twice(2));
  WriteLn('| two calls R ', N);
  N := ShowR(MakeR('c'), MakeR('d')) + ShowR(MakeR('e'), MakeR('f'));
  WriteLn('| two plain R ', N);
  N := ShowI(MakeI('i'), MakeI('j')) + ShowI(MakeI('k'), MakeI('l'));
  WriteLn('| two plain I ', N);
  WriteLn('in line ', ShowR(MakeR('c'), MakeR('d')), ' ', ShowI(MakeI('i'), MakeI('j')));
  WriteLn('end run');
end;

begin
  try
    Run;
    WriteLn('end');
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
Makec Maked ShowR ~d ~c | plain R -1
Makec Maked ProcR ~d ~c | proc R
Makei Makej ShowI | plain I 0
Makeh Makek ShowH | plain H 2
Makes Maket ShowS | plain S 4
Makec Maked TU.Show ~d ~c | generic R 4
Makei Makej TU.Show | generic I 4
Makeh Makek TU.Show | generic H 4
Makes Maket TU.Show | generic S 4
Makec Maked TBox.Show ~d ~c | record R 2
Makei Makej TBox.Show | record I 2
Makec Maked TGen.Show ~d ~c | class R 3
Makeh Makek TGen.Show | class H 3
Makec Twice TU.ShowOne Maked Twice TU.ShowOne ~d ~c | two calls R 6
Makec Maked ShowR Makee Makef ShowR ~f ~e ~d ~c | two plain R -2
Makei Makej ShowI Makek Makel ShowI | two plain I 0
in line Makec Maked ShowR -1 Makei Makej ShowI 0
~d ~c end run
~? ~j ~i ~l ~k ~j ~i ~k ~h ~j ~i ~k ~h ~j ~i ~k ~h ~j ~i end
*)
