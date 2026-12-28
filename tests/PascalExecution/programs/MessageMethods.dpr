program MessageMethods;
{ Message methods and TObject.Dispatch (TO-DO-PAS "Native Pascal: Message Methods and TObject.Dispatch"): a message
  dispatched to the message method of the object's class or its nearest ancestor that has one, whatever its name, by the
  Word the record starts with; to DefaultHandler where none has, or the Word is 0 or $C000 and above; a bare inherited
  in a message method calls the ancestor's of the same message, or DefaultHandler, with a typed or an untyped parameter
  either side; an override of a message method handles the same message; called by name a message method is static.
  The base class is MessageBase's, given as a .nlib too. Delphi's dcc64 37.0 prints the same. }

uses
  MessageBase;

type
  TDerived = class(TBase)
    procedure NewOne(var M: TMsg); message 1;
    procedure Three(var M); message 3;
  end;

  TDeeper = class(TDerived)
    procedure Three(var M: TMsg); message 3;
    procedure Four(var M: TBigMsg); message 4;
    procedure OtherTwo(var M); message 2;
  end;

  TOverriding = class(TBase)
    procedure One(var M: TMsg); override;
    procedure Eight(var M: TMsg); message 9;
  end;

procedure TDerived.NewOne(var M: TMsg);
begin
  Writeln('derived one ', M.Value);
  inherited;
  Writeln('after ', M.Value);
end;

procedure TDerived.Three(var M);
begin
  Writeln('derived three ', TMsg(M).Value);
  inherited;
end;

procedure TDeeper.Three(var M: TMsg);
begin
  Writeln('deeper three ', M.Value);
  inherited;
end;

procedure TDeeper.Four(var M: TBigMsg);
begin
  Writeln('four ', M.Msg);
  M.Result := 44;
end;

procedure TDeeper.OtherTwo(var M);
begin
  Writeln('deeper two ', TMsg(M).Value);
  inherited;
end;

procedure TOverriding.One(var M: TMsg);
begin
  Writeln('overriding one ', M.Value);
  inherited;
end;

procedure TOverriding.Eight(var M: TMsg);
begin
  Writeln('overriding eight as nine ', M.Value);
  inherited;
end;

procedure Send(O: TObject; Id: Word; Value: Integer);
var
  M: TMsg;
begin
  M.Id := Id;
  M.Value := Value;
  O.Dispatch(M);
end;

var
  B: TBase;
  D: TDerived;
  E: TDeeper;
  V: TOverriding;
  P: TPlain;
  O: TObject;
  Big: TBigMsg;
  M: TMsg;
begin
  B := TBase.Create;
  D := TDerived.Create;
  E := TDeeper.Create;
  V := TOverriding.Create;
  P := TPlain.Create;
  O := TObject.Create;
  Writeln('-- base');
  Send(B, 1, 5);
  Send(B, 2, 6);
  Send(B, 3, 7);
  Writeln('-- derived');
  Send(D, 1, 5);
  Send(D, 2, 6);
  Send(D, 3, 7);
  Writeln('-- deeper');
  Send(E, 1, 5);
  Send(E, 2, 6);
  Send(E, 3, 7);
  Big.Msg := 4;
  Big.Result := 0;
  E.Dispatch(Big);
  Writeln('result ', Big.Result);
  Big.Msg := $10004;
  E.Dispatch(Big);
  Writeln('-- outside');
  Send(E, 0, 1);
  Send(E, $C000, 2);
  Send(E, $BFFF, 3);
  Send(O, 1, 4);
  Send(P, 7, 8);
  Send(P, 1, 9);
  Writeln('-- overriding');
  Send(V, 1, 5);
  Send(V, 8, 6);
  Send(V, 9, 7);
  Writeln('-- by name');
  D.CallOne;
  B.CallOne;
  M.Id := 1;
  M.Value := 20;
  TBase(V).One(M);
  TBase(V).Eight(M);
  B.Free;
  D.Free;
  E.Free;
  V.Free;
  P.Free;
  O.Free;
end.

(* Output:
-- base
base one 5
base two 6
default 2 6
default 3 7
-- derived
derived one 5
base one 5
after 6
base two 6
default 2 6
derived three 7
default 3 7
-- deeper
derived one 5
base one 5
after 6
deeper two 6
base two 6
default 2 6
deeper three 7
derived three 7
default 3 7
four 4
result 44
four 65540
-- outside
default 0 1
default 49152 2
default 49151 3
seven 8
-- overriding
overriding one 5
base one 5
base eight 6
overriding eight as nine 7
default 9 7
-- by name
base one 10
base one 10
base one 20
base eight 21
*)

(* Libraries: MessageBase *)
