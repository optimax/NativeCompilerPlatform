program RoutineAddressMethodRaise;
{ An exception that leaves a routine called through a method pointer made of a TMethod whose code is the routine's
  address (TO-DO-PAS "Native Pascal: An Exception Through a TMethod's Code Given a Routine's Address"), as dcc64 37.0
  lets it go: to the method pointer's caller, its class and message kept, through a try-finally between them, after a
  var parameter's change; for a routine of an object and parameters a method passes as its address takes them, its
  address given through a Pointer and directly, and through a published event written by System.TypInfo's
  SetMethodProp; a routine of a record of 12 bytes too; and the program going on after each. }
uses
  System.SysUtils, System.Classes, System.TypInfo;

type
  TOwner = class
    Tag: Integer;
  end;
  TTextEvent = procedure(const S: string; var Count: Integer) of object;
  TSpan = record
    First, Last, Step: Integer;
  end;
  TSpanEvent = procedure(const S: TSpan) of object;
  TSource = class(TPersistent)
  private
    FOnClick: TNotifyEvent;
  published
    property OnClick: TNotifyEvent read FOnClick write FOnClick;
  end;
  EOwnerError = class(Exception)
    Code: Integer;
  end;

procedure OnRaise(Self: TOwner; Sender: TObject);
var
  E: EOwnerError;
begin
  WriteLn('  raising ', Self.Tag, ' ', Sender <> nil);
  E := EOwnerError.CreateFmt('raised by %d', [Self.Tag]);
  E.Code := Self.Tag * 10;
  raise E;
end;

procedure OnText(Self: TOwner; const S: string; var Count: Integer);
begin
  Inc(Count);
  if S = '' then
    raise EArgumentException.Create('empty text');
  WriteLn('  text ', S, ' ', Count);
end;

procedure OnSpan(Self: TOwner; const S: TSpan);
begin
  if S.Step <= 0 then
    raise ERangeError.CreateFmt('step %d of %d..%d', [S.Step, S.First, S.Last]);
  WriteLn('  span ', S.First, '..', S.Last);
end;

procedure CallEvent(E: TNotifyEvent; Sender: TObject);
begin
  try
    E(Sender);
    WriteLn('  not raised');
  finally
    WriteLn('  finally in CallEvent');
  end;
end;

var
  Owner: TOwner;
  M: TMethod;
  P: Pointer;
  E: TNotifyEvent;
  T: TTextEvent;
  N: Integer;
  Source: TSource;
  Span: TSpan;

begin
  Owner := TOwner.Create;
  Owner.Tag := 3;
  M.Data := Owner;

  WriteLn('through a Pointer:');
  P := @OnRaise;
  M.Code := P;
  try
    TNotifyEvent(M)(nil);
    WriteLn('  not raised');
  except
    on X: EOwnerError do
      WriteLn('  caught ', X.ClassName, ' ', X.Message, ' ', X.Code);
  end;

  WriteLn('through a try-finally:');
  E := TNotifyEvent(M);
  try
    CallEvent(E, Owner);
  except
    on X: Exception do
      WriteLn('  caught again ', X.Message);
  end;

  WriteLn('directly, with a var parameter:');
  M.Code := @OnText;
  T := TTextEvent(M);
  N := 0;
  T('one', N);
  try
    T('', N);
  except
    on X: EArgumentException do
      WriteLn('  caught ', X.ClassName, ' ', X.Message, ' ', N);
  end;
  T('two', N);

  WriteLn('a published event:');
  Source := TSource.Create;
  M.Code := @OnRaise;
  SetMethodProp(Source, 'OnClick', M);
  try
    Source.OnClick(Source);
  except
    on X: Exception do
      WriteLn('  caught event ', X.Message);
  end;
  Source.Free;

  WriteLn('a record:');
  M.Code := @OnSpan;
  Span.First := 1;
  Span.Last := 9;
  Span.Step := 2;
  TSpanEvent(M)(Span);
  Span.Step := 0;
  try
    TSpanEvent(M)(Span);
  except
    on X: ERangeError do
      WriteLn('  caught ', X.ClassName, ' ', X.Message);
  end;

  Owner.Free;
  WriteLn('done');
end.

(* Output:
through a Pointer:
  raising 3 FALSE
  caught EOwnerError raised by 3 30
through a try-finally:
  raising 3 TRUE
  finally in CallEvent
  caught again raised by 3
directly, with a var parameter:
  text one 1
  caught EArgumentException empty text 2
  text two 3
a published event:
  raising 3 TRUE
  caught event raised by 3
a record:
  span 1..9
  caught ERangeError step 0 of 1..9
done
*)
