unit MessageBase;
{ MessageMethods.dpr's base class, whose message methods its descendants in the program inherit, override and replace;
  given as a .nlib too, whose $DispatchMessage the program's joins (TO-DO-PAS "Native Pascal: Message Methods and
  TObject.Dispatch"). }

interface

const
  WM_TWO = 2;

type
  TMsg = record
    Id: Word;
    Value: Integer;
  end;

  TBigMsg = record
    Msg: Cardinal;
    Result: Integer;
  end;

  TBase = class
    procedure DefaultHandler(var Message); override;
    procedure One(var M: TMsg); message 1;
    procedure Two(var M: TMsg); message WM_TWO;
    procedure Eight(var M: TMsg); message 8;
    procedure CallOne;
  end;

  TPlain = class
    procedure Seven(var M: TMsg); message 7;
  end;

implementation

procedure TBase.DefaultHandler(var Message);
begin
  Writeln('default ', TMsg(Message).Id, ' ', TMsg(Message).Value);
end;

procedure TBase.One(var M: TMsg);
begin
  Writeln('base one ', M.Value);
  M.Value := M.Value + 1;
end;

procedure TBase.Two(var M: TMsg);
begin
  Writeln('base two ', M.Value);
  inherited;
end;

procedure TBase.Eight(var M: TMsg);
begin
  Writeln('base eight ', M.Value);
end;

procedure TBase.CallOne;
var
  M: TMsg;
begin
  M.Id := 1;
  M.Value := 10;
  One(M);
end;

procedure TPlain.Seven(var M: TMsg);
begin
  Writeln('seven ', M.Value);
  inherited;
end;

end.
