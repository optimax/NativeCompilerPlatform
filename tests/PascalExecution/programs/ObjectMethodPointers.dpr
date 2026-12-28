program ObjectMethodPointers;

{ Method pointers of an old-style object type's methods, as dcc64 37.0 makes them (TO-DO-PAS "Native Pascal: Method Pointers
  of an Object's Methods"): the pointer holds the object's address (TMethod.Data), so a field changed after it is made is
  seen; a virtual method's code resolved through the object's table when the pointer is made (P^.V, Self.V and a bare V in
  a method), but bound to the type of a variable it is named on (D.V, with D do V); made of a field's, an element's and a
  function's result's object; procedures, functions with a result and var parameters; passed as an argument; compared
  through TMethod; nil. }

{$APPTYPE CONSOLE}

type
  TProc0 = procedure of object;
  TFunc1 = function(A: Integer): Integer of object;
  TStrFunc = function(const Prefix: string): string of object;
  TVarProc = procedure(var N: Integer; S: string) of object;

  PBase = ^TBase;
  TBase = object
    X: Integer;
    Name: string;
    constructor Init(AX: Integer; const AName: string);
    procedure Show;
    function Add(A: Integer): Integer;
    procedure V; virtual;
    function Describe(const Prefix: string): string; virtual;
    procedure Bump(var N: Integer; S: string);
    procedure TakeOwn;
  end;

  TDer = object(TBase)
    procedure V; virtual;
    function Describe(const Prefix: string): string; virtual;
    procedure Grab;
  end;

  TPlain = object
    S: string;
    procedure Say;
  end;

  THolder = record
    Count: Integer;
    Item: TDer;
    Items: array[1..2] of TBase;
  end;

var
  Kept: TProc0;

constructor TBase.Init(AX: Integer; const AName: string);
begin
  X := AX;
  Name := AName;
end;

procedure TBase.Show;
begin
  Writeln('Show ', X);
end;

function TBase.Add(A: Integer): Integer;
begin
  Result := X + A;
end;

procedure TBase.V;
begin
  Writeln('TBase.V ', X, ' ', Name);
end;

function TBase.Describe(const Prefix: string): string;
begin
  Result := Prefix + ' base ' + Name;
end;

procedure TBase.Bump(var N: Integer; S: string);
begin
  N := N + X;
  Writeln('Bump ', S, ' ', N);
end;

procedure TBase.TakeOwn;
begin
  Kept := Show;
  Kept;
  Kept := V;
  Kept;
  Kept := Self.V;
  Kept;
end;

procedure TDer.V;
begin
  Writeln('TDer.V ', X, ' ', Name);
end;

function TDer.Describe(const Prefix: string): string;
begin
  Result := Prefix + ' der ' + Name;
end;

procedure TDer.Grab;
begin
  Kept := V;
  Kept;
  Kept := Self.V;
  X := X + 100;
  Kept;
  X := X - 100;
end;

procedure TPlain.Say;
begin
  Writeln('Say ', S);
end;

procedure Call(P: TProc0);
begin
  P;
end;

function Pick(var H: THolder; I: Integer): PBase;
begin
  Inc(H.Count);
  Result := @H.Items[I];
end;

var
  B: TBase;
  D: TDer;
  PB: PBase;
  L: TPlain;
  H: THolder;
  P0, P1, P2: TProc0;
  F1: TFunc1;
  F: TStrFunc;
  VP: TVarProc;
  N: Integer;
begin
  B.Init(1, 'b');
  P0 := B.Show;
  P0;
  B.X := 2;
  P0;
  Writeln('data ', TMethod(P0).Data = @B, ' assigned ', Assigned(P0));
  F1 := B.Add;
  Writeln('add ', F1(10));
  B.X := 3;
  Writeln('add ', F1(10));
  D.Init(4, 'd');
  P0 := D.V;
  P0;
  PB := @D;
  P0 := PB^.V;
  P0;
  P0 := PB^.Show;
  P0;
  with D do P0 := V;
  P0;
  B.TakeOwn;
  D.TakeOwn;
  D.Grab;
  L.S := 'hi';
  P0 := L.Say;
  L.S := 'there';
  P0;
  Call(L.Say);
  Call(B.Show);
  P1 := D.V;
  P2 := PB^.V;
  Writeln('same code ', TMethod(P1).Code = TMethod(P2).Code, ' same data ', TMethod(P1).Data = TMethod(P2).Data);
  P2 := B.V;
  Writeln('other code ', TMethod(P1).Code = TMethod(P2).Code, ' other data ', TMethod(P1).Data = TMethod(P2).Data);
  F := PB^.Describe;
  Writeln(F('via'));
  F := B.Describe;
  Writeln(F('direct'));
  VP := D.Bump;
  N := 10;
  VP(N, 'once');
  VP(N, 'twice');
  Writeln('N ', N);
  H.Count := 0;
  H.Item.Init(5, 'item');
  H.Items[1].Init(6, 'one');
  H.Items[2].Init(7, 'two');
  P1 := H.Item.V;
  P1;
  P1 := H.Items[2].V;
  P1;
  P1 := Pick(H, 1)^.V;
  P1;
  Writeln('count ', H.Count);
  P1 := Pick(H, 2)^.V;
  H.Items[2].Name := 'changed';
  P1;
  Writeln('count ', H.Count);
  P0 := nil;
  Writeln('nil ', Assigned(P0));
end.
(* Output:
Show 1
Show 2
data TRUE assigned TRUE
add 12
add 13
TDer.V 4 d
TDer.V 4 d
Show 4
TDer.V 4 d
Show 3
TBase.V 3 b
TBase.V 3 b
Show 4
TDer.V 4 d
TDer.V 4 d
TDer.V 4 d
TDer.V 104 d
Say there
Say there
Show 3
same code TRUE same data TRUE
other code FALSE other data FALSE
via der d
direct base b
Bump once 14
Bump twice 18
N 18
TDer.V 5 item
TBase.V 7 two
TBase.V 6 one
count 1
TBase.V 7 changed
count 2
nil FALSE
*)
