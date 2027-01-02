# WeatherSchedule

[![CI](https://github.com/MachidaNaoki/WeatherSchedule/actions/workflows/ci.yml/badge.svg)](https://github.com/MachidaNaoki/WeatherSchedule/actions/workflows/ci.yml)

予定に、その場所・日付の天気予報を重ねて表示し、悪天候と重なる予定を警告する Windows デスクトップアプリです。画面を開かなくても、バッチとして実行すれば警告を Windows の通知で受け取れます。

設計手法の学習を兼ねたプロジェクトで、Clean Architecture と TDD で開発しています。

![カレンダー画面](docs/images/calendar.png)

予定の保存先が違う 2 つの版があります。画面・天気警告・警告通知バッチは、どちらの版でも同じように使えます。

| | Google カレンダー版 | ローカル版 |
|---|---|---|
| 予定の保存先 | Google カレンダー | PC 内の DB |
| Google アカウントへのログイン | 必要 | 不要 |
| 向いている使い方 | 普段の Google カレンダーの予定をそのまま使う | アカウントの用意をせずに、すぐ使い始める |

2 つの版はデータを別々のフォルダに保存するため、互いに影響しません。この README の画像は Google カレンダー版のものです。ローカル版には「ログアウト」のメニューがありません。

## 解決したい課題

屋外の予定は、当日になって悪天候に気づくと、キャンセル料がかかったり、代わりの予定を考える時間が取れなかったりします。

WeatherSchedule は、予定と、その場所・日付の天気予報を突き合わせ、悪天候と重なる予定を自動で検出して警告します。
早めにキャンセルや変更を判断できるようにして、次の 2 つを狙っています。

- **キャンセルコストを抑える**: キャンセル料が発生する前に判断できる
- **代わりの予定を考える時間を確保する**: 直前ではなく、余裕をもって代案を立てられる

## 主な機能

- **場所ごとの天気つきカレンダー**: 1 週間分の予定を場所ごとの行に並べ、各日の天気予報をアイコンで表示します。位置情報を登録していない場所の予定は、下の段にまとめて表示します。
- **天気警告**: 予定ごとに「どの日の、どの天気なら警告するか」を設定できます。条件に当たった予定は赤く表示し、マウスを合わせると警告の理由(どの日がどの天気か)を表示します。
  - 例: ハイキングは「当日の雨・雪・雷・霧」に加えて「前日の雨・雪」(登山道がぬかるむため)で警告する
- **警告通知バッチ**: 指定した期間の予定を天気予報と照合し、条件に当たった予定を Windows のトースト通知で知らせます。通知には、予定のタイトル・期間・場所と、警告の理由(どの日がどの天気か)を表示します。使い方は「[警告通知バッチを使う](#警告通知バッチを使う)」を見てください。
- **予定の登録・更新・削除**: Google カレンダー版は Google カレンダーの予定を直接読み書きし、ローカル版は PC 内の DB に保存します。
- **場所の管理**: 場所名と緯度・経度を登録し、天気予報の取得に使います。

| 予定の編集(警告条件の設定) | 場所の管理 |
|---|---|
| ![予定の編集画面](docs/images/schedule-edit.png) | ![場所管理画面](docs/images/location-master-list.png) |

| 警告通知バッチの通知 |
|---|
| ![警告通知バッチのトースト通知](docs/images/weather-warning-toast.png) |

### 現状の制限

- **繰り返し予定には対応していません。** Google カレンダー版では、Google カレンダーで繰り返し設定している予定は、カレンダー画面に表示されません。
- Google カレンダー版が読み書きするのは、ログインしたアカウントのメインのカレンダーだけです。
- ローカル版の予定は、他の端末と共有できません。2 つの版の間で予定を移す機能もありません。

## 技術スタック

| 分類 | 使用技術 | 選定理由 |
|---|---|---|
| 言語・ランタイム | C# / .NET 11 | 静的型付け言語であり、業務ルールを型で表現できる。共用体の網羅性検査により、状態の追加に伴う実装漏れもコンパイル時に検出できる。AI によるコード生成・変更にも、型システムとコンパイラがガードレールとして働く。マルチプラットフォーム向けのフレームワークや開発情報が豊富で、将来の展開にも対応しやすい。 |
| UI | WPF | Windows 向けデスクトップアプリの UI フレームワークで、MVVM による画面とロジックの分離を実現しやすい。 |
| UI パターン | MVVM(CommunityToolkit.Mvvm) | 画面ロジックを ViewModel に集約して View と分離し、画面の振る舞いを理解・保守しやすくする。プロパティ変更通知やコマンドの定型コードは、ソースジェネレーターで削減できる。 |
| 永続化 | Entity Framework Core + SQLite(場所マスタ・天気のキャッシュ・Google カレンダー版の認証トークン・ローカル版の予定) | シングルユーザーでの利用が前提で、DB サーバーの要らない組み込み型データベースで十分。データアクセスは Entity Framework Core で抽象化し、永続化処理の実装負担を減らす。 |
| 外部 API(予定、Google カレンダー版) | Google Calendar API | 利用者の多い Google カレンダーと連携すれば、既存の予定管理環境をそのまま使え、幅広いユーザーが導入しやすい。 |
| 外部 API(天気) | Open-Meteo | API キーの取得・管理が不要で、予報と過去の気象データを同じ形式のリクエスト・レスポンスで取得できる。 |
| 通知 | Windows App SDK(トースト通知) | Microsoft 標準の通知 API で、インストーラーを使わない exe からもトースト通知を出せる。ランタイムを出力に含められるため、別途インストールしなくても動く。 |
| 認証(Google カレンダー版) | Google OAuth 2.0(Google.Apis.Auth) | Google Calendar API へのアクセスに必要な認可を、Google 標準の OAuth 2.0 で行う。 |
| 共用体の網羅検査 | Sundew.DiscriminatedUnions | switch 文の網羅性をアナライザー(SDU0001)で検査し、共用体に状態を追加したときの処理漏れを検出できる。 |
| テスト | xUnit / Moq / WireMock.Net | Moq で依存関係を差し替えて個々の処理を検証し、外部 API 連携は WireMock.Net で HTTP 通信を含めて検証する。 |
| CI / CD | GitHub Actions | push・Pull Request のたびにビルドとテストを自動実行し、変更による不具合や既存機能への影響を継続的に検出する。バージョンのタグを付けると、ローカル版をビルドし、GitHub Releases に下書きとして登録する。 |

## アーキテクチャ

中心は業務ルールを持つドメインで、外側ほど技術の詳細に近くなります。依存は常に内側に向かい、アプリの外にあるもの(利用者、スケジューラ、外部 API、DB、Windows の通知)とやり取りするのは一番外側の部品だけです。

```mermaid
flowchart TB
    User(["利用者"])
    Scheduler(["スケジューラ<br/>(タスク スケジューラ等)"])
    GCal[("Google Calendar API<br/>(Google カレンダー版のみ)")]
    OM[("Open-Meteo API")]
    Db[("SQLite")]
    Toast(["Windows の通知"])

    subgraph FD["フレームワーク・ドライバ"]
        View["View<br/>(WPF)"]
        Batch["Batch"]
        Sdk["Windows App SDK"]
        Cache["Cache"]
        Client["API Client<br/>(Google SDK・HTTP)"]
        Ef["EF Core"]

        subgraph IA["インターフェースアダプタ"]
            VM["ViewModel"]
            Repo["Repository<br/>QueryRepository<br/>(EF Core)"]
            Adapter["Adapter<br/>(ACL)"]
            Notifier["Notifier"]

            subgraph UC["ユースケース"]
                ScreenUC["画面用の UseCase"]
                BatchUC["バッチ用の UseCase"]

                subgraph EN["ドメイン"]
                    Schedule["予定"]
                    Warning["警告条件"]
                    Location["場所マスタ"]
                end
            end
        end
    end

    User <--> View
    View --> VM --> ScreenUC
    Scheduler --> Batch --> BatchUC
    ScreenUC --> Schedule
    ScreenUC --> Location
    ScreenUC --> Warning
    BatchUC --> Warning
    ScreenUC ---> Repo
    ScreenUC ---> Adapter
    BatchUC ---> Repo
    BatchUC ---> Adapter
    BatchUC --> Notifier --> Sdk --> Toast
    Adapter --> Client
    Adapter --> Cache --> Client
    Client --> GCal
    Client --> OM
    Repo --> Ef
    Cache --> Ef
    Ef --> Db
```

矢印は呼び出し・通信の流れです。画面は利用者が操作し、バッチはスケジューラから定期的に起動する使い方を想定しています。外側の部品を呼ぶ箇所はインターフェースを通しているため、コードの依存は常に内側に向かいます。予定の読み書きだけは版によって通る部品が違い、Google カレンダー版は Adapter から Google Calendar API へ、ローカル版は Repository から SQLite へ進みます。

### プロジェクトの分け方

どの版でも使う共通のプロジェクトと、版ごとのプロジェクト(`.GoogleCalendar`・`.Local` が付くもの)に分け、それぞれ `Shared`・`GoogleCalendar`・`Local` フォルダに置いています。テストは、それぞれの中の `Tests` フォルダにまとめています。参照は「版 → 共通」の向きだけで、版どうしは参照しません。図の各層とは、次のように対応します。

| 図の層 | 共通 | Google カレンダー版 | ローカル版 |
|---|---|---|---|
| ドメイン | `Domain` | | |
| ユースケース | `Application` | `Application.GoogleCalendar`(ログイン・ログアウト、予定と座標の取得) | |
| インターフェースアダプタ | `Presentation`(ViewModel)<br/>`Infrastructure`(場所の Repository・天気の Adapter)<br/>`Infrastructure.WindowsNotification`(Notifier) | `Presentation.GoogleCalendar`(ログイン・ログアウトの ViewModel)<br/>`Infrastructure.GoogleCalendar`(予定の Adapter) | `Infrastructure.Local`(予定の Repository・QueryService) |
| フレームワーク・ドライバ | `Wpf`(View)<br/>`Batch`(バッチの共通の流れ)<br/>`Infrastructure`(天気の Cache・API Client、EF Core)<br/>`Infrastructure.WindowsNotification`(Windows App SDK) | `Wpf.GoogleCalendar`(ログイン・ログアウトの View)<br/>`Infrastructure.GoogleCalendar`(予定の API Client、認証) | `Infrastructure.Local`(EF Core) |
| 組み立て(DI 合成ルート) | | `Composition.GoogleCalendar`<br/>`Desktop.GoogleCalendar`・`Batch.GoogleCalendar`(exe) | `Composition.Local`<br/>`Desktop.Local`・`Batch.Local`(exe) |

exe は版ごとに、画面の `WeatherSchedule.exe` とバッチの `WeatherSchedule.Batch.exe` の 2 つです。互いに依存せず、同じ版の画面とバッチが、予定とローカルの DB を共有します。共有する DB の定義とマイグレーション、両方が使う DI の登録は、`Composition.*` に置いています。

### Domain: 業務ルール

| モデル | 持っているルール |
|---|---|
| 予定 | タイトル・期間・場所・説明・警告条件をまとめた集約です。更新・削除は、すべて集約のメソッドを通して行います |
| 警告条件 | 「開始日から何日前・何日後の」「どの天気なら」警告するかの組です。開始日から判定する日付を求め、その日の天気が条件に当たるかを判定します |
| 場所マスタ | 場所名と緯度・経度です。同じ場所名は登録できません |

場所名・緯度・経度・予定のタイトルや期間などの値も、それぞれ検証済みの型として Domain に置いています。

### 外側の部品

- **UseCase**: カレンダー画面の表示用に、予定を場所ごとにまとめ、ドメインの警告条件で判定した警告の有無を付けて返します。バッチ用には、照合する予定を選ぶものと、天気と照合して警告条件に当たった予定を Notifier に渡すものに分けます。バッチは、その経過をコンソールに表示します。
- **ViewModel**: 画面の状態と操作を持ちます。WPF には依存しません。
- **Repository / QueryRepository**: ドメイン・ユースケースが定めたインターフェースを、EF Core で SQLite を読み書きして実装します(場所マスタ、ローカル版の予定)。
- **Adapter(ACL)**: ドメイン・ユースケースが定めたインターフェースを、外部 API を呼んで実装します(天気、Google カレンダー版の予定)。SDK・HTTP の型とドメインの型を変換し、外部の都合が内側に入り込まないようにします。
- **Notifier**: ユースケースが定めたインターフェースを、Windows のトースト通知で実装します。通知の文面もここで組み立てます。
- **API Client**: SDK や HTTP を呼びます。業務の知識は持ちません。
- **Cache**: 天気の応答だけを SQLite にキャッシュします。Google カレンダーの予定はキャッシュせず、毎回取得します。

### 設計上の判断

- **版の違いは、部品の差し替えだけで表す**
  業務ルールとユースケースは版の違いを知らず、予定を読み書きするインターフェースの実装を、版ごとの DI 合成ルートで選びます。ローカル版は、ログインが要らないので、その画面も Google の SDK も含みません。
- **予定の状態は Google カレンダーにだけ持つ(Google カレンダー版)**
  警告条件も、Google カレンダーの予定の拡張プロパティ(ExtendedProperties)に JSON で保存しています。ローカルの DB には予定を保存せず、場所マスタ・認証トークン・天気のキャッシュだけを置きます。他の端末で予定を変更しても、アプリ側のデータと食い違いません。
- **同時更新の失敗は、版によらず同じ意味に揃える**
  Google カレンダー版は、更新・削除時に ETag を送り、Google カレンダー側で先に変更・削除されていた場合の 412・404 を検出します。Google の SDK はこれらを例外で通知するため、SDK との境目である Adapter でこの 2 つだけを捕まえ、「他で変更された」という 1 つの業務上の意味を表す共用体のケースに変えて返します。ローカル版は DB に持つバージョン番号で検出し、同じケースを返します。通信失敗など想定外の例外は包み直さず、そのまま通します。
- **天気の取得元は Adapter が日付で振り分ける**
  Open-Meteo は予報と過去の実績で API が分かれています。Adapter が日付ごとにどちらから取るかを振り分けるので、過去の予定にもその日の天気を表示できます。

## AI と開発するためのガードレール

開発には Claude Code を使っています。方針を文章で指示しても、AI が毎回守るとは限りません。そこで、ルールはできるだけ型とビルドで強制し、逸脱したコードはそもそも書けない・ビルドが通らない状態にすることを意識しました。

- **層の依存の向きをプロジェクト参照で固定する**
  層ごとにプロジェクトを分けているため、内側の層から外側の層のクラスは参照できません。
- **型と生成方法で、不正な状態を作れなくする**
  検証済みの値は専用の型で表し、その型は検証を通る生成方法でしか作れないようにしています。検証付きの Factory は失敗を共用体で返し、コンストラクタは不正な値に例外を投げます。受け取る側は、型を見れば検証済みだとわかります。例えば、場所が決まった状態で開く場所登録画面は、場所名を検証済みの型で受け取ります。そのため、この画面には場所名の検証失敗というケースが型の上で存在しません。
- **共用体の網羅性をビルドエラーにする**
  想定内の失敗(入力値の不正、他での変更など)は例外ではなく共用体で返します。switch 式の網羅漏れ(CS8509)と、switch 文の網羅漏れ(Sundew.DiscriminatedUnions の SDU0001)はエラーに設定しています。失敗ケースを追加すると、処理していない箇所でビルドが止まります。

## テスト

TDD で、テストを先に書いてから実装しています。テストプロジェクトは、テスト対象のプロジェクト名に `.Tests` を付けた名前(例: `Domain.Tests`・`Infrastructure.Local.Tests`)で、本体と同じディレクトリ構成にしています。

テストダブルは「外部との接続が必要か」で使い分けています。

| 対象 | テストの方法 |
|---|---|
| ドメインモデル・ユースケース・ViewModel | Moq でインターフェースを差し替える |
| 外部 HTTP API(Google Calendar・Open-Meteo) | WireMock.Net で HTTP レベルの応答を検証する |
| EF Core + SQLite | モックにせず、一時ファイルの実 SQLite に対して実行する。DB のマイグレーションも、新規の DB と既存の DB(Google カレンダー版)に適用して確かめる |

テストは Google の認証情報なしで実行できます。

```powershell
dotnet test WeatherSchedule.slnx
```

## 今後の予定

- **繰り返し予定への対応**: 繰り返し予定も、各回ごとに天気を照合して警告できるようにする
- **警告条件・表示情報の追加**: 警告の条件にできる天気の種類と、予定に表示する天気の情報を増やす
- **Web 化**: ブラウザから使えるようにする
- **スマホアプリ化**: 外出先でも予定と警告を確認できるようにする
- **AI による代替予定の提案**: 警告が出た予定について、天気に合わせた代わりの予定を AI が提案する

業務ルール(Domain)とユースケース(Application)を画面や外部 API から切り離しているため、警告通知バッチは、既存の警告条件の判定や天気の取得を再利用し、バッチ用の UseCase と外側の部品を足して実装しました。ローカル版も、予定の保存先を差し替えて実装しています。Web・スマホ対応も、同じように既存の Domain・Application を再利用し、外側の層を追加する形で実装できる想定です。

## 動かし方

どちらの版も、Windows 10 バージョン 2004 以降(64 ビット)で動きます。

### ローカル版を使う

.NET のインストールも、事前の設定も、ログインも要りません。

1. [Releases](https://github.com/MachidaNaoki/WeatherSchedule/releases) から `WeatherSchedule.Local-v<バージョン>-win-x64.zip` をダウンロードして展開する
2. `WeatherSchedule.Local\Desktop\` にある `WeatherSchedule.exe` を起動する

予定と場所の登録、警告条件の設定、警告通知の受け取りまでの詳しい手順は、[ローカル版の使い方](docs/usage-local.md)を見てください。

exe にはコード署名をしていないため、初回の起動時に「Windows によって PC が保護されました」と表示されることがあります。その場合は、上の Releases からダウンロードしたものであることを確かめてから、「詳細情報」→「実行」を選びます。

同梱している .NET と Windows App SDK などには、Microsoft のライセンス条項が適用される部品があります。ダウンロードして使う場合は、[THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt) に書かれた条項に同意したものとします。

データベース(`weatherschedule.db`)は、`%LOCALAPPDATA%\WeatherSchedule.Local\` フォルダに、初回起動時に自動で作られます。

### ソースコードからビルドする

.NET 11 SDK が必要です。

```powershell
dotnet build WeatherSchedule.slnx
```

ローカル版の `WeatherSchedule.exe` は、`Local\Desktop.Local\bin\Debug\net11.0-windows\` にできます。

### Google カレンダー版を使う

Google アカウントが必要です。また、Google の OAuth 審査を受けていないため、自分で Google Cloud の OAuth クライアントを用意する必要があります。ダウンロードしてもそのままでは動かないので、ビルド済みのアプリは配布していません。上の手順でビルドしてから、次の設定をします。

1. [Google Cloud Console](https://console.cloud.google.com/) でプロジェクトを作成し、Google Calendar API を有効にする
2. OAuth 同意画面を設定し、自分の Google アカウントをテストユーザーに追加する
3. 認証情報で「OAuth クライアント ID」(アプリケーションの種類: デスクトップ アプリ)を作成し、JSON をダウンロードする
4. ダウンロードした JSON を `client_secret.json` という名前で、`%LOCALAPPDATA%\WeatherSchedule\` フォルダに置く(フォルダが無ければ作る)
   - 例: `C:\Users\<ユーザー名>\AppData\Local\WeatherSchedule\client_secret.json`
   - データベース(`weatherschedule.db`)も同じフォルダに、初回起動時に自動で作られる
5. `GoogleCalendar\Desktop.GoogleCalendar\bin\Debug\net11.0-windows\` にできる `WeatherSchedule.exe` を起動する。初回はブラウザが開くので、Google アカウントでログインしてカレンダーへのアクセスを許可する

### 警告通知バッチを使う

先に同じ版の画面を起動して、場所の登録と、予定への警告条件の設定を済ませておきます。Google カレンダー版では、Google アカウントへのログインも必要です。

バッチの `WeatherSchedule.Batch.exe` は、次のフォルダにあります。

- Google カレンダー版: `GoogleCalendar\Batch.GoogleCalendar\bin\Debug\net11.0-windows10.0.19041.0\win-x64\`
- ローカル版(ダウンロードしたもの): `WeatherSchedule.Local\Batch\`
- ローカル版(ビルドしたもの): `Local\Batch.Local\bin\Debug\net11.0-windows10.0.19041.0\win-x64\`

照合する期間の開始日と最終日を `yyyy-MM-dd` で指定します。最終日も期間に含みます。

```powershell
.\WeatherSchedule.Batch.exe 2026-12-29 2027-01-04
```

実行の経過はコンソールに表示します。警告の有無と内容は、天気データの出典へのリンクを付けられる通知だけで知らせます。次は Google カレンダー版の例です。ローカル版では「ログインを確認しています...」の行が出ません。

```text
対象期間: 2026-12-29～2027-01-04
ログインを確認しています...
予定を取得しています...
場所が未登録のため対象外:
  大阪
2件の予定を天気予報と照合しています...
照合が終わりました。警告する予定がある場合は、Windows の通知でお知らせします
```

引数の誤り、未ログイン(Google カレンダー版だけ)、想定外のエラーのメッセージは、標準エラー出力に出します。

終了コードは次のとおりです。

| 終了コード | 意味 |
|---|---|
| 0 | 正常に終わった(警告する予定が無かった場合も含む) |
| 1 | 通信の失敗など、想定外のエラーが起きた |
| 2 | 引数に誤りがある |
| 3 | Google アカウントにログインしていない(Google カレンダー版だけ) |

バッチ自身は定期実行の機能を持たないので、実行するタイミングと期間は自由に決められます。手動で実行しても、タスク スケジューラやほかのツールから呼び出しても構いません。例えば毎日実行するなら、次のようなスクリプトを `.ps1` ファイルに保存し、Windows のタスク スケジューラに登録します。今日から 7 日間を照合し、バッチの終了コードをそのまま返す例です。

```powershell
$start = (Get-Date).ToString('yyyy-MM-dd')
$end = (Get-Date).AddDays(6).ToString('yyyy-MM-dd')
& 'C:\<配置したフォルダ>\WeatherSchedule.Batch.exe' $start $end
exit $LASTEXITCODE
```

## データの扱い

このアプリが予定や Google アカウントの情報をどう扱うかを示す、プライバシーポリシーです。

- **アクセスする情報**: Google カレンダー版は、Google カレンダーの予定(タイトル・日時・場所・説明・警告条件)にアクセスします。求める権限は、自分が所有するカレンダーの予定の表示と編集(`calendar.events.owned`)だけです。ローカル版は、Google アカウントにアクセスしません。
- **使い道**: 予定の表示・編集と、天気の警告にだけ使います。Google カレンダー版では、警告条件を Google カレンダーの予定に書き込みます。
- **PC に保存するもの**: どちらの版も、登録した場所と天気のキャッシュを、PC 内のデータベースに保存します。ほかに、版ごとに次のものを保存します。
  - Google カレンダー版: 認証トークンを、Windows の機能(DPAPI)で暗号化して保存します。元に戻せるのは、同じ PC の同じ Windows ユーザーだけです。取得した予定は保存しません。
  - ローカル版: 予定(タイトル・日時・場所・説明・警告条件)を保存します。暗号化はしていません。
- **通知**: 警告通知バッチの通知には、予定のタイトル・期間・場所を表示します。通知は、Windows の通知センターにも残ります。
- **ログ**: 原因を調べるためのログを、データベースと同じフォルダの `logs` に 14 日分残します。予定の内容と認証トークンは記録しません。ただし、エラーの詳細には、外部サービスが返した文が含まれることがあります。
- **外部への送信**: 予定を、開発者や第三者のサーバーには送りません。Open-Meteo に送るのは、場所の緯度・経度と日付だけです。
- **削除**: アプリを終了してから `weatherschedule.db` を削除すると、登録した場所と、ローカル版の予定が消えます。Google カレンダーの予定は残ります。Google カレンダー版では、ログアウトすると、認証トークンを無効にして削除します。アプリのアクセスは、[Google アカウントの設定](https://myaccount.google.com/connections)からも取り消せます。

Google から取得した情報の利用は、Limited Use の要件を含む [Google API サービスのユーザーデータに関するポリシー](https://developers.google.com/terms/api-services-user-data-policy)に従います。

## ライセンス

[MIT License](LICENSE) です。使っているライブラリのライセンスは、[THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt) を見てください。

外部 API には、それぞれの利用条件があります。

- **Open-Meteo**: 天気データは [Open-Meteo](https://open-meteo.com/) から取得しています([CC BY 4.0](https://creativecommons.org/licenses/by/4.0/))。取得した天気コードを、アプリの分類に変換して表示しています。無料の API を使っているため、利用は非商用に限られ、1 日 10,000 回未満などの上限があります([利用規約](https://open-meteo.com/en/terms))。
- **Google Calendar API**: 自分で用意した OAuth クライアントで使うため、[Google API の利用規約](https://developers.google.com/terms)と[ユーザーデータに関するポリシー](https://developers.google.com/terms/api-services-user-data-policy)に従ってください。このアプリは Google が提供・推奨するものではありません。
