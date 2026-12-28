program ConstructorNamedBare;

{ A constructor named bare in a class method (TO-DO-PAS "Native Pascal: A Constructor Named Bare in a Class Method"): it
  constructs an object of Self's class, as Self.Create does, a descendant's when the class method is called through it:
  Result := Create, Create(N), Create.Free, with Create do, an object assigned from it, in a routine nested in a class
  method, a virtual constructor overridden by the descendant, and a class method of a class with one constructor.
  dcc64's output. }

{$APPTYPE CONSOLE}

type
  TA = class
    Name: string;
    constructor Create; overload; virtual;
    constructor Create(const N: string); overload;
    class function Make: TA;
    class function MakeNamed(const N: string): TA;
    class function MakeSelf: TA;
    class function MakeNested: TA;
    class procedure Show;
    destructor Destroy; override;
  end;

  TB = class(TA)
    constructor Create; override;
    class function MakeB: TA;
  end;

  TC = class
    V: Integer;
    constructor Create;
    class function New: TC;
  end;

constructor TA.Create;
begin
  Name := 'plain ' + ClassName;
  Writeln('TA.Create ', ClassName);
end;

constructor TA.Create(const N: string);
begin
  Name := N;
  Writeln('TA.Create(N) ', N, ' ', ClassName);
end;

destructor TA.Destroy;
begin
  Writeln('Destroy ', Name);
  inherited;
end;

class function TA.Make: TA;
begin
  Result := Create;
end;

class function TA.MakeNamed(const N: string): TA;
begin
  Result := Create(N);
end;

class function TA.MakeSelf: TA;
begin
  Result := Self.Create;
end;

class function TA.MakeNested: TA;

  function Inner: TA;
  begin
    Result := Create('inner');
  end;

begin
  Result := Inner;
end;

class procedure TA.Show;
var
  O: TA;
begin
  O := Create;
  Writeln('Show ', O.Name);
  O.Free;
  with Create do
  begin
    Writeln('with ', Name);
    Free;
  end;
  Create.Free;
end;

constructor TB.Create;
begin
  inherited;
  Writeln('TB.Create');
end;

class function TB.MakeB: TA;
begin
  Result := Create;
end;

constructor TC.Create;
begin
  V := 7;
end;

class function TC.New: TC;
begin
  Result := Create;
end;

var
  A: TA;
  C: TC;
begin
  A := TA.Make;
  Writeln(A.Name, ' ', A.ClassName);
  A.Free;
  A := TB.Make;
  Writeln(A.Name, ' ', A.ClassName);
  A.Free;
  A := TB.MakeB;
  Writeln(A.Name, ' ', A.ClassName);
  A.Free;
  A := TA.MakeNamed('n1');
  A.Free;
  A := TB.MakeNamed('n2');
  Writeln(A.Name, ' ', A.ClassName);
  A.Free;
  A := TB.MakeSelf;
  Writeln(A.Name, ' ', A.ClassName);
  A.Free;
  A := TB.MakeNested;
  Writeln(A.Name, ' ', A.ClassName);
  A.Free;
  TA.Show;
  TB.Show;
  C := TC.New;
  Writeln(C.V, ' ', C.ClassName);
  C.Free;
end.

(* Output:
TA.Create TA
plain TA TA
Destroy plain TA
TA.Create TB
TB.Create
plain TB TB
Destroy plain TB
TA.Create TB
TB.Create
plain TB TB
Destroy plain TB
TA.Create(N) n1 TA
Destroy n1
TA.Create(N) n2 TB
n2 TB
Destroy n2
TA.Create TB
TB.Create
plain TB TB
Destroy plain TB
TA.Create(N) inner TB
inner TB
Destroy inner
TA.Create TA
Show plain TA
Destroy plain TA
TA.Create TA
with plain TA
Destroy plain TA
TA.Create TA
Destroy plain TA
TA.Create TB
TB.Create
Show plain TB
Destroy plain TB
TA.Create TB
TB.Create
with plain TB
Destroy plain TB
TA.Create TB
TB.Create
Destroy plain TB
7 TC
*)
