program ObjectVirtualIndexes;
{ An index after virtual in an old-style object type's method (virtual 5), which dcc64 37.0 takes and npas took as a
  syntax error until TO-DO-PAS "Native Pascal: Object Type Declarations dcc64 Refuses": the method is virtual as without
  the index, called through a pointer as the method of the table the object holds; a descendant's method of its name
  overrides it with the same index, another or none, and a method without an index is overridden by one with an index;
  the table's pointer is laid out as for virtual alone, and TypeOf and SizeOf see it so; indexes of any integer constant
  of 32 bits, a constant's too. Written for these checks. }

{$APPTYPE CONSOLE}

const
  KIndex = 7;

type
  PBase = ^TBase;
  TBase = object
    B: Byte;
    constructor Init;
    procedure V; virtual 5;
    procedure W; virtual KIndex;
    procedure X; virtual;
    procedure Y; virtual -1;
    procedure Z; virtual 3000000000;
  end;

  TSame = object(TBase)
    C: Byte;
    procedure V; virtual 5;
    procedure X; virtual 9;
  end;

  TOther = object(TBase)
    procedure V; virtual;
    procedure W; virtual 11;
    procedure Y; virtual 0;
    procedure Z; virtual High(Integer);
  end;

  TPlain = object
    B: Byte;
  end;

  TLate = object(TPlain)
    constructor Init;
    procedure V; virtual 10;
  end;

constructor TBase.Init;
begin
end;

procedure TBase.V; begin Writeln('TBase.V ', B); end;
procedure TBase.W; begin Writeln('TBase.W'); end;
procedure TBase.X; begin Writeln('TBase.X'); end;
procedure TBase.Y; begin Writeln('TBase.Y'); end;
procedure TBase.Z; begin Writeln('TBase.Z'); end;

procedure TSame.V; begin Writeln('TSame.V ', B, ' ', C); end;
procedure TSame.X; begin Writeln('TSame.X'); end;

procedure TOther.V; begin Writeln('TOther.V'); end;
procedure TOther.W; begin Writeln('TOther.W'); end;
procedure TOther.Y; begin Writeln('TOther.Y'); end;
procedure TOther.Z; begin Writeln('TOther.Z'); end;

constructor TLate.Init;
begin
end;

procedure TLate.V; begin Writeln('TLate.V ', B); end;

procedure CallAll(P: PBase);
begin
  P^.V;
  P^.W;
  P^.X;
  P^.Y;
  P^.Z;
end;

var
  O: TBase;
  S: TSame;
  T: TOther;
  L: TLate;
  P: PBase;
begin
  Writeln('sizes: ', SizeOf(TBase), ' ', SizeOf(TSame), ' ', SizeOf(TOther), ' ', SizeOf(TPlain), ' ', SizeOf(TLate));
  O.Init;
  O.B := 1;
  S.Init;
  S.B := 2;
  S.C := 3;
  T.Init;
  T.B := 4;
  L.Init;
  L.B := 5;
  Writeln('tables: ', TypeOf(O) = TypeOf(TBase), ' ', TypeOf(S) = TypeOf(TSame), ' ', TypeOf(S) = TypeOf(TBase), ' ',
    TypeOf(L) = TypeOf(TLate));
  CallAll(@O);
  CallAll(@S);
  CallAll(@T);
  P := @S;
  Writeln('size through a pointer: ', SizeOf(P^));
  S.V;
  O.V;
  L.V;
end.

(* Output:
sizes: 16 17 16 1 16
tables: TRUE TRUE FALSE TRUE
TBase.V 1
TBase.W
TBase.X
TBase.Y
TBase.Z
TSame.V 2 3
TBase.W
TSame.X
TBase.Y
TBase.Z
TOther.V
TOther.W
TBase.X
TOther.Y
TOther.Z
size through a pointer: 17
TSame.V 2 3
TBase.V 1
TLate.V 5
*)
