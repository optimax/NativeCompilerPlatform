program Calculator;
{ A calculator of arithmetic expressions, written as a real program is (TO-DO-PAS "Aster: The Parser Corpus and
  Checks"): a scanner, a recursive descent parser and an evaluator, with variables. Written for these checks. }

{$APPTYPE CONSOLE}
{$R+}
{$Q+}

uses
  System.SysUtils, System.Math, System.Generics.Collections;

type
  TTokenKind = (tkNumber, tkName, tkPlus, tkMinus, tkStar, tkSlash, tkCaret, tkOpen, tkClose, tkAssign, tkEnd);

  TToken = record
    Kind: TTokenKind;
    Text: string;
    Value: Double;
  end;

  ECalcError = class(Exception)
  private
    FPosition: Integer;
  public
    constructor Create(const Msg: string; APosition: Integer);
    property Position: Integer read FPosition;
  end;

  TScanner = class
  private
    FText: string;
    FPos: Integer;
    FToken: TToken;
    procedure SkipBlanks;
  public
    constructor Create(const AText: string);
    procedure Next;
    property Token: TToken read FToken;
    property Position: Integer read FPos;
  end;

  TCalculator = class
  private
    FScanner: TScanner;
    FVariables: TDictionary<string, Double>;
    function Expression: Double;
    function Term: Double;
    function Factor: Double;
    function Primary: Double;
    procedure Expect(Kind: TTokenKind);
  public
    constructor Create;
    destructor Destroy; override;
    function Evaluate(const Line: string): Double;
  end;

const
  Operators: set of Char = ['+', '-', '*', '/', '^', '(', ')', '='];
  Prompt = '> ';

{ ECalcError }

constructor ECalcError.Create(const Msg: string; APosition: Integer);
begin
  inherited CreateFmt('%s at %d', [Msg, APosition]);
  FPosition := APosition;
end;

{ TScanner }

constructor TScanner.Create(const AText: string);
begin
  inherited Create;
  FText := AText;
  FPos := 1;
  Next;
end;

procedure TScanner.SkipBlanks;
begin
  while (FPos <= Length(FText)) and (FText[FPos] <= ' ') do
    Inc(FPos);
end;

procedure TScanner.Next;
var
  Start: Integer;
  C: Char;
begin
  SkipBlanks;
  FToken := Default(TToken);
  if FPos > Length(FText) then
  begin
    FToken.Kind := tkEnd;
    Exit;
  end;
  Start := FPos;
  C := FText[FPos];
  case C of
    '0'..'9', '.':
      begin
        while (FPos <= Length(FText)) and CharInSet(FText[FPos], ['0'..'9', '.']) do
          Inc(FPos);
        FToken.Kind := tkNumber;
        FToken.Text := Copy(FText, Start, FPos - Start);
        if not TryStrToFloat(FToken.Text, FToken.Value, TFormatSettings.Invariant) then
          raise ECalcError.Create('Bad number ' + FToken.Text, Start);
      end;
    'a'..'z', 'A'..'Z', '_':
      begin
        repeat
          Inc(FPos);
        until (FPos > Length(FText)) or not CharInSet(FText[FPos], ['a'..'z', 'A'..'Z', '_', '0'..'9']);
        FToken.Kind := tkName;
        FToken.Text := Copy(FText, Start, FPos - Start);
      end;
  else
    if not (C in Operators) then
      raise ECalcError.Create('Unexpected ' + QuotedStr(C), Start);
    Inc(FPos);
    FToken.Text := C;
    FToken.Kind := if C = '+' then tkPlus
      else if C = '-' then tkMinus
      else if C = '*' then tkStar
      else if C = '/' then tkSlash
      else if C = '^' then tkCaret
      else if C = '(' then tkOpen
      else if C = ')' then tkClose
      else tkAssign;
  end;
end;

{ TCalculator }

constructor TCalculator.Create;
begin
  inherited;
  FVariables := TDictionary<string, Double>.Create;
  FVariables.Add('pi', Pi);
  FVariables.Add('e', Exp(1));
end;

destructor TCalculator.Destroy;
begin
  FVariables.Free;
  FScanner.Free;
  inherited Destroy;
end;

procedure TCalculator.Expect(Kind: TTokenKind);
begin
  if FScanner.Token.Kind <> Kind then
    raise ECalcError.Create('Unexpected ' + FScanner.Token.Text, FScanner.Position);
  FScanner.Next;
end;

function TCalculator.Expression: Double;
begin
  Result := Term;
  while FScanner.Token.Kind in [tkPlus, tkMinus] do
    if FScanner.Token.Kind = tkPlus then
    begin
      FScanner.Next;
      Result := Result + Term;
    end
    else
    begin
      FScanner.Next;
      Result := Result - Term;
    end;
end;

function TCalculator.Term: Double;
var
  Divisor: Double;
begin
  Result := Factor;
  while FScanner.Token.Kind in [tkStar, tkSlash] do
  begin
    var Multiply := FScanner.Token.Kind = tkStar;
    FScanner.Next;
    if Multiply then
      Result := Result * Factor
    else
    begin
      Divisor := Factor;
      if IsZero(Divisor) then
        raise ECalcError.Create('Division by zero', FScanner.Position);
      Result := Result / Divisor;
    end;
  end;
end;

function TCalculator.Factor: Double;
begin
  Result := Primary;
  if FScanner.Token.Kind = tkCaret then
  begin
    FScanner.Next;
    Result := Power(Result, Factor);
  end;
end;

function TCalculator.Primary: Double;
var
  Name: string;
begin
  case FScanner.Token.Kind of
    tkNumber:
      begin
        Result := FScanner.Token.Value;
        FScanner.Next;
      end;
    tkName:
      begin
        Name := FScanner.Token.Text;
        FScanner.Next;
        if not FVariables.TryGetValue(Name, Result) then
          raise ECalcError.Create('Unknown ' + Name, FScanner.Position);
      end;
    tkMinus:
      begin
        FScanner.Next;
        Result := -Primary;
      end;
    tkOpen:
      begin
        FScanner.Next;
        Result := Expression;
        Expect(tkClose);
      end;
  else
    raise ECalcError.Create('Expression expected', FScanner.Position);
  end;
end;

function TCalculator.Evaluate(const Line: string): Double;
var
  Target: string;
begin
  FreeAndNil(FScanner);
  FScanner := TScanner.Create(Line);
  Target := '';
  if FScanner.Token.Kind = tkName then
  begin
    var Saved := FScanner.Token.Text;
    var Rest := Copy(Line, FScanner.Position, MaxInt).TrimLeft;
    if Rest.StartsWith('=') then
    begin
      Target := Saved;
      FScanner.Next;
      Expect(tkAssign);
    end
    else
    begin
      FreeAndNil(FScanner);
      FScanner := TScanner.Create(Line);
    end;
  end;
  Result := Expression;
  Expect(tkEnd);
  if Target <> '' then
    FVariables.AddOrSetValue(Target, Result);
end;

var
  Calc: TCalculator;
  Line: string;

begin
  Calc := TCalculator.Create;
  try
    while not Eof do
    begin
      Write(Prompt);
      ReadLn(Line);
      if Line.Trim.IsEmpty then
        Continue;
      if SameText(Line.Trim, 'quit') then
        Break;
      try
        WriteLn(FloatToStr(Calc.Evaluate(Line)));
      except
        on E: ECalcError do
          WriteLn('Error: ', E.Message);
        on E: EMathError do
          WriteLn('Math error: ', E.Message);
      end;
    end;
  finally
    Calc.Free;
  end;
end.
