program Exceptions;
{ Exceptions: raise, try … except with on handlers in order, else and a bare except, try … finally on every way out
  (an exception, Exit, Break, Continue), raise; to an outer handler, Exit in a function's try with a finally that sets
  Result, the exception freed by its handler however it ends, unless re-raised or acquired, ExceptObject, an exception in
  a constructor destroying the object, HNIR's failures as SysUtils' exceptions (EDivByZero, EInvalidCast), an abstract
  method's EAbstractError, Abort, and an exception not handled, which ends the program with exit code 1. }
uses
  SysUtils;

var
  Freed: Integer;
  Log: string;

type
  ETracked = class(Exception)
  public
    Code: Integer;
    constructor Create(const Msg: string; ACode: Integer);
    destructor Destroy; override;
  end;

  EOther = class(Exception);

  TFragile = class
  public
    Name: string;
    constructor Create(Fail: Boolean);
    destructor Destroy; override;
  end;

  TShape = class
    function Area: Integer; virtual; abstract;
  end;

constructor ETracked.Create(const Msg: string; ACode: Integer);
begin
  inherited Create(Msg);
  Code := ACode;
end;

destructor ETracked.Destroy;
begin
  Inc(Freed);
  inherited;
end;

constructor TFragile.Create(Fail: Boolean);
begin
  Name := 'fragile';
  if Fail then
    raise ETracked.Create('cannot make', 7);
end;

destructor TFragile.Destroy;
begin
  Log := Log + 'destroyed ' + Name + ';';
  inherited;
end;

procedure Note(const S: string);
begin
  Log := Log + S + ';';
end;

function Classify(N: Integer): string;
begin
  try
    case N of
      1: raise ETracked.Create('one', 1);
      2: raise EOther.Create('two');
      3: raise EConvertError.Create('three');
      4: raise TObject.Create;
    end;
    Result := 'none';
  except
    on E: ETracked do
      Result := 'tracked ' + E.Message + ' ' + Chr(Ord('0') + E.Code);
    on E: EOther do
      Result := 'other ' + E.ClassName;
    on Exception do
      Result := 'exception';
  else
    Result := 'anything';
  end;
end;

function Guarded: Integer;
begin
  Result := 1;
  try
    Exit;
  finally
    Result := 2;
  end;
end;

function Reraised: string;
begin
  try
    try
      raise ETracked.Create('inner', 2);
    except
      on E: ETracked do
      begin
        Note('handled ' + E.Message);
        raise;
      end;
    end;
  except
    on E: Exception do
      Result := 'again ' + E.Message;
  end;
end;

procedure Loops;
var
  I: Integer;
begin
  for I := 1 to 3 do
    try
      if I = 1 then Continue;
      if I = 3 then Break;
      Note('body ' + Chr(Ord('0') + I));
    finally
      Note('finally ' + Chr(Ord('0') + I));
    end;
  try
    Note('before exit');
    Exit;
  finally
    Note('exit finally');
  end;
end;

var
  Kept: TObject;
  Shape: TShape;
  Fragile: TFragile;
  Zero: Integer;
begin
  WriteLn(Classify(0));
  WriteLn(Classify(1));
  WriteLn(Classify(2));
  WriteLn(Classify(3));
  WriteLn(Classify(4));
  WriteLn('freed ', Freed);
  WriteLn('guarded ', Guarded);
  WriteLn(Reraised, ' freed ', Freed);
  WriteLn(Log);
  Log := '';
  Loops;
  WriteLn(Log);
  Log := '';
  try
    try
      Note('try');
      raise EOther.Create('through');
    finally
      Note('finally');
    end;
  except
    on E: EOther do Note('caught ' + E.Message);
  end;
  WriteLn(Log);
  { An exception raised in a handler frees the one it handles. }
  Freed := 0;
  try
    try
      raise ETracked.Create('first', 1);
    except
      raise EOther.Create('second');
    end;
  except
    on E: Exception do WriteLn(E.Message, ' freed ', Freed);
  end;
  { AcquireExceptionObject keeps the exception from being freed; ExceptObject is the one being handled. }
  try
    raise ETracked.Create('kept', 3);
  except
    WriteLn('ExceptObject ', ExceptObject.ClassName);
    Kept := AcquireExceptionObject;
  end;
  WriteLn('kept ', (Kept as ETracked).Message, ' freed ', Freed);
  Kept.Free;
  WriteLn('freed ', Freed, ' outside ', ExceptObject = nil);
  { A constructor that raises destroys its object. }
  Log := '';
  try
    Fragile := TFragile.Create(True);
    Fragile.Free;
  except
    on E: ETracked do Note('constructor ' + E.Message);
  end;
  WriteLn(Log);
  Fragile := TFragile.Create(False);
  WriteLn(Fragile.Name);
  Fragile.Free;
  { HNIR's failures as SysUtils' exceptions. }
  Zero := 0;
  try
    WriteLn(10 div Zero);
  except
    on E: EDivByZero do WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    WriteLn((TObject.Create as Exception).Message);
  except
    on E: EInvalidCast do WriteLn(E.ClassName, ': ', E.Message);
  end;
  Shape := TShape.Create;
  try
    Shape.Area;
  except
    on E: EAbstractError do WriteLn(E.ClassName, ': ', E.Message);
  end;
  Shape.Free;
  try
    Abort;
  except
    on E: EAbort do WriteLn(E.ClassName, ': ', E.ToString);
  end;
  raise ETracked.Create('Not handled', 9);
end.
(* Output:
none
tracked one 1
other EOther
exception
anything
freed 1
guarded 2
again inner freed 2
handled inner;
finally 1;body 2;finally 2;finally 3;before exit;exit finally;
try;finally;caught through;
second freed 1
ExceptObject ETracked
kept kept freed 1
freed 2 outside TRUE
destroyed fragile;constructor cannot make;
fragile
EDivByZero: Division by zero
EInvalidCast: Invalid class typecast
EAbstractError: Abstract Error
EAbort: Operation aborted
*)
(* ExitCode: 1 *)
