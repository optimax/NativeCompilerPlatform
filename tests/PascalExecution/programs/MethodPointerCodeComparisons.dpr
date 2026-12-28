program MethodPointerCodeComparisons;
{ A method pointer's address compared with a pointer (TO-DO-PAS "Native Pascal: A Method Pointer's Address Compared
  With a Pointer"), as dcc64 37.0 compares them: @E = P, P = @E and @E <> P compare the method pointer's code with a
  Pointer, a routine's address (@Routine), a TMethod's code and a method's code (@TFoo.Method), whatever the object;
  of a method pointer made of a TMethod whose code is a routine's address, the routine's address; of a variable, a
  field read by a property and a nil method pointer. }
uses
  System.SysUtils, System.Classes;

type
  TOwner = class
    Tag: Integer;
    FOnNote: TNotifyEvent;
    procedure Click(Sender: TObject);
    procedure Other(Sender: TObject);
    property OnNote: TNotifyEvent read FOnNote write FOnNote;
  end;
  TPair = record
    S: string;
    N: Integer;
  end;
  TPairEvent = procedure(const P: TPair) of object;

procedure TOwner.Click(Sender: TObject);
begin
  WriteLn('  click ', Tag);
end;

procedure TOwner.Other(Sender: TObject);
begin
  WriteLn('  other ', Tag);
end;

procedure Quiet(Self: TOwner; Sender: TObject);
begin
  WriteLn('  quiet ', Self.Tag);
end;

procedure Loud(Self: TOwner; Sender: TObject);
begin
  WriteLn('  loud ', Self.Tag);
end;

procedure OnPair(Self: TOwner; const P: TPair);
begin
  WriteLn('  pair ', P.S, ' ', P.N);
end;

var
  Owner, Second: TOwner;
  M: TMethod;
  P, Q: Pointer;
  E, F: TNotifyEvent;
  G: TPairEvent;

begin
  Owner := TOwner.Create;
  Owner.Tag := 3;
  Second := TOwner.Create;
  Second.Tag := 4;

  WriteLn('a routine''s address:');
  M.Data := Owner;
  P := @Quiet;
  M.Code := P;
  E := TNotifyEvent(M);
  Q := @Loud;
  WriteLn('  ', @E = P, ' ', P = @E, ' ', @E <> P, ' ', @E = Q, ' ', @E <> Q, ' ', Q = @E);
  WriteLn('  ', @E = @Quiet, ' ', @E = @Loud, ' ', @Quiet = @E, ' ', @E <> @Loud);
  WriteLn('  ', @E = TMethod(E).Code, ' ', @E = M.Code, ' ', TMethod(E).Code = @E);
  E(nil);

  WriteLn('a routine of a managed record:');
  M.Code := @OnPair;
  G := TPairEvent(M);
  WriteLn('  ', @G = @OnPair, ' ', @G = P);

  WriteLn('a method''s code:');
  F := Owner.Click;
  Q := @TOwner.Click;
  WriteLn('  ', @F = Q, ' ', @F = P, ' ', @F <> Q, ' ', Q = @F);
  F := Second.Click;
  WriteLn('  ', @F = Q, ' ', @F = @TOwner.Other);
  F := Second.Other;
  WriteLn('  ', @F = Q, ' ', @F = @TOwner.Other);

  WriteLn('a property:');
  Owner.OnNote := E;
  WriteLn('  ', @Owner.OnNote = P, ' ', @Owner.OnNote = Q, ' ', P = @Owner.OnNote);
  Owner.OnNote := Second.Click;
  WriteLn('  ', @Owner.OnNote = P, ' ', @Owner.OnNote = Q);

  WriteLn('nil:');
  F := nil;
  P := nil;
  WriteLn('  ', @F = P, ' ', @F = nil, ' ', @E = P, ' ', @F <> Q);

  Second.Free;
  Owner.Free;
end.

(* Output:
a routine's address:
  TRUE TRUE FALSE FALSE TRUE FALSE
  TRUE FALSE TRUE TRUE
  TRUE TRUE TRUE
  quiet 3
a routine of a managed record:
  TRUE FALSE
a method's code:
  TRUE FALSE FALSE TRUE
  TRUE FALSE
  FALSE TRUE
a property:
  TRUE FALSE TRUE
  FALSE TRUE
nil:
  TRUE TRUE FALSE TRUE
*)
