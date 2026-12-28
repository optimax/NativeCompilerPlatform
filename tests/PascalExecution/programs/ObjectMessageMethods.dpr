program ObjectMessageMethods;
{ A message method of an old-style object type, message and its second constant (message 5; 6;), which dcc64 37.0 takes
  and npas took as a syntax error until TO-DO-PAS "Native Pascal: An Object Message Method's Second Constant": the method
  is virtual, the type given a table whose pointer is laid out as for virtual, and TypeOf and SizeOf see it so; a
  descendant's method of its name overrides it whatever its constants, with message or virtual, and a message method
  overrides a virtual one; a method of another name with the same constants overrides nothing; called on a variable the
  method is bound by the variable's type, through a pointer by the table the object holds; inherited calls the
  ancestor's; abstract after it is taken, a descendant giving the body. Written for these checks. }

{$APPTYPE CONSOLE}

const
  KSecond = 6;

type
  TMsg = record
    Id: Integer;
  end;

  PBase = ^TBase;
  TBase = object
    X: Integer;
    constructor Init;
    procedure M(var Msg: TMsg); message 5; 6;
    procedure N(var Msg: TMsg); message 7; KSecond + 2;
    procedure Q(var Msg: TMsg); message 9; 10;
    procedure V(var Msg: TMsg); virtual;
    procedure A(var Msg: TMsg); message 11; -1; abstract;
  end;

  TDerived = object(TBase)
    procedure M(var Msg: TMsg); message 5; 99;
    procedure N(var Msg: TMsg); message 98; 8;
    procedure R(var Msg: TMsg); message 9; 10;
    procedure V(var Msg: TMsg); message 3; 3000000000;
    procedure A(var Msg: TMsg); message 11; Cardinal(4);
  end;

  TThird = object(TDerived)
    procedure M(var Msg: TMsg); virtual;
    procedure N(var Msg: TMsg); message 12; 13;
  end;

  TNoFields = object
    procedure M(var Msg); message 1; 2;
  end;

  TNoMore = object(TNoFields)
  end;

  TByte = object
    B: Byte;
    procedure M(var Msg); message 1; 2;
  end;

  TWord = object
    W: Word;
    procedure M(var Msg); message 1; 2;
    procedure N(var Msg); message 3; 4;
  end;

  TPlain = object
    X: Integer;
    procedure M(var Msg);
  end;

constructor TBase.Init;
begin
end;

procedure TBase.M(var Msg: TMsg); begin Writeln('TBase.M ', Msg.Id, ' ', X); end;
procedure TBase.N(var Msg: TMsg); begin Writeln('TBase.N'); end;
procedure TBase.Q(var Msg: TMsg); begin Writeln('TBase.Q'); end;
procedure TBase.V(var Msg: TMsg); begin Writeln('TBase.V'); end;

procedure TDerived.M(var Msg: TMsg); begin Writeln('TDerived.M'); inherited M(Msg); end;
procedure TDerived.N(var Msg: TMsg); begin Writeln('TDerived.N'); inherited; end;
procedure TDerived.R(var Msg: TMsg); begin Writeln('TDerived.R'); end;
procedure TDerived.V(var Msg: TMsg); begin Writeln('TDerived.V'); inherited V(Msg); end;
procedure TDerived.A(var Msg: TMsg); begin Writeln('TDerived.A ', Msg.Id); end;

procedure TThird.M(var Msg: TMsg); begin Writeln('TThird.M'); inherited; end;
procedure TThird.N(var Msg: TMsg); begin Writeln('TThird.N'); inherited N(Msg); end;

procedure TNoFields.M(var Msg); begin Writeln('TNoFields.M'); end;
procedure TByte.M(var Msg); begin Writeln('TByte.M'); end;
procedure TWord.M(var Msg); begin Writeln('TWord.M'); end;
procedure TWord.N(var Msg); begin Writeln('TWord.N'); end;
procedure TPlain.M(var Msg); begin Writeln('TPlain.M'); end;

procedure CallAll(P: PBase; var Msg: TMsg);
begin
  P^.M(Msg);
  P^.N(Msg);
  P^.Q(Msg);
  P^.V(Msg);
end;

var
  B: TBase;
  D: TDerived;
  T: TThird;
  Fresh: TDerived;
  W: TWord;
  P: PBase;
  Msg: TMsg;
begin
  Writeln('sizes: ', SizeOf(TBase), ' ', SizeOf(TDerived), ' ', SizeOf(TThird), ' ', SizeOf(TNoFields), ' ', SizeOf(TNoMore),
    ' ', SizeOf(TByte), ' ', SizeOf(TWord), ' ', SizeOf(TPlain));
  Writeln('tables: ', TypeOf(TNoFields) <> nil, ' ', TypeOf(TNoMore) <> TypeOf(TNoFields));
  Msg.Id := 42;
  Fresh.M(Msg);
  W.N(Msg);
  B.Init;
  B.X := 1;
  D.Init;
  D.X := 2;
  T.Init;
  T.X := 3;
  Writeln('tables: ', TypeOf(B) = TypeOf(TBase), ' ', TypeOf(D) = TypeOf(TDerived), ' ', TypeOf(T) = TypeOf(TDerived));
  CallAll(@B, Msg);
  CallAll(@D, Msg);
  CallAll(@T, Msg);
  P := @D;
  P^.A(Msg);
  P := @T;
  P^.A(Msg);
  Writeln('size through a pointer: ', SizeOf(P^));
end.

(* Output:
sizes: 16 16 16 8 8 16 16 4
tables: TRUE TRUE
TDerived.M
TBase.M 42 0
TWord.N
tables: TRUE TRUE FALSE
TBase.M 42 1
TBase.N
TBase.Q
TBase.V
TDerived.M
TBase.M 42 2
TDerived.N
TBase.N
TBase.Q
TDerived.V
TBase.V
TThird.M
TDerived.M
TBase.M 42 3
TThird.N
TDerived.N
TBase.N
TBase.Q
TDerived.V
TBase.V
TDerived.A 42
TDerived.A 42
size through a pointer: 16
*)
