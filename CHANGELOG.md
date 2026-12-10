# Changelog

이 프로젝트의 주요 변경을 기록한다. 형식은 [Keep a Changelog](https://keepachangelog.com/ko/1.1.0/) 를 따른다.

## [Unreleased]

### Added
- GitHub Actions CI(`.github/workflows/ci.yml`) — `main` 푸시 · PR 마다 세 SPA 의 테스트 · 타입 검사, 빌드, 단위 · 기능 · 통합 · 브라우저 테스트. 실패하면 테스트 결과 · Playwright 트레이스를 아티팩트로
- Local 프로파일의 `App:PublicOrigin` 기본값 — 고른 SPA(`SpaClient`)의 dev 서버 출처(서버 어셈블리 메타데이터 `SpaProxyServerUrl`). 다른 SPA 로 띄울 때 `App__PublicOrigin` 을 맞추지 않아도 된다. `appsettings.Local.json` 의 값과 템플릿의 `publicOrigin` 치환은 없앴다
- Batch 없이 만든 앱의 OAuth 토큰 정리 — `Authentication:OAuthServer:TokenPruning:RunInServer` 면 Server 의 `OAuthTokenPruneWorker` 가 Batch Job 과 같은 규칙으로 정리한다(기본 false, 템플릿 `--batch false` 가 true 로 만든다)
- 구성에서 뺀 OAuth 클라이언트의 사용 중지 — 기동할 때 구성에 없는 클라이언트의 권한을 모두 비운다(지우지 않는다, 경고 로그). 다시 넣으면 다시 켜진다
- OAuth 서버 키 교체 — 서명 · 암호화 인증서를 배열(`SigningCertificates[]` · `EncryptionCertificates[]`)로 겹쳐 둔다. 지금 유효한 것 중 만료가 가장 늦은 인증서로 서명하고 JWKS 에는 모두 싣는다 — 새 인증서를 유효 시작을 미래로 미리 넣고, 그 시각 뒤 재기동하고, 가장 긴 토큰 수명 뒤에 이전 것을 뺀다(README). 단일 키 `SigningCertificate` · `EncryptionCertificate` 는 없앴다(Gcp `Secrets` 도 `…Certificates--0`)
- 다른 출처의 브라우저 앱이 OAuth 엔드포인트를 쓴다 — 구성 `Authentication:OAuthServer:AllowedOrigins` 의 출처에만 `/connect/*` · `/.well-known/*` CORS(GET · POST, 자격 증명 없음, `UseSkeletonOAuthServerCors`). Fetch Metadata 는 세션 쿠키가 실린 cross-site 변경 요청만 막는다 — 쿠키 없는 토큰 요청은 통과
- 관리 화면 — SPA 세 개의 `/admin`: 그룹(만들기 · 고치기 · 지우기, 이메일로 구성원 넣기 · 빼기, 역할 지정), 역할(만들기 · 고치기 · 지우기, 권한 체크박스). 상단 바의 "관리" 링크는 `authorization.manage` 가 있을 때만. 사용자 찾기 API `GET /api/authorization/users?email=`(정확히 일치, Account 도메인 `GetByEmailAsync`). E2E: 관리자가 만든 그룹 · 역할의 권한이 구성원에게 닿는다
- 패스키로 비밀번호 없이 로그인 — .NET 10 Identity 내장 WebAuthn(`/api/auth/passkey/options` · `login`, 관리 `/api/account/passkeys`), RP ID 는 `App:PublicOrigin` 의 호스트, 패스키는 2단계 인증을 건너뛴다. 저장 `identity_user_passkey`(Identity 스키마 3판 — `AddCommon` 이 모든 앱에 같은 판을 정한다, 마이그레이션 `AddPasskeys`). 마지막 로그인 수단 검사에 패스키를 센다. SPA 세 개: `webauthn` 모듈, 로그인 화면의 "패스키로 로그인", 내 계정의 「패스키」 절. E2E 는 Playwright 가상 인증기로 등록 · 로그인
- 2단계 인증 — 인증 앱(TOTP, 서버가 그린 QR 코드) 또는 메일 코드, 복구 코드 10개(1회용), "이 브라우저 기억하기". 로그인은 202 `{providers}` 뒤 `POST /api/auth/login/2fa`, 소셜 로그인도 두 번째 단계를 거친다(`/login?step=two-factor`). 관리 `/api/account/two-factor`(세션 쿠키만) — 켜기는 꺼져 있을 때만, 끄기는 비밀번호 재확인. 쿠키 `__Host-tfa` · `__Host-tfa-remember`(SameSite=Lax). SPA 세 개: 로그인의 두 번째 단계 화면, 내 계정의 「2단계 인증」 절. 패키지 QRCoder 1.8
- 이메일 확인 — 이메일을 확인해야 로그인한다(`RequireConfirmedEmail`, 비밀번호 · 소셜). 가입은 로그인하지 않고 확인 링크를 메일로 보낸다(`{App:PublicOrigin}/confirm-email?userId=…&code=…`, 2시간). `POST /api/auth/email/confirm`(틀리면 400 `INVALID_TOKEN_ERROR`) · `resend`(항상 202). 확인 전 계정은 비밀번호가 맞을 때만 403 `EMAIL_NOT_CONFIRMED_ERROR`(AUTH006) — 틀리면 같은 401 이고 잠금 횟수도 센다. 기존 계정은 마이그레이션 `ConfirmExistingEmails` 가 확인된 것으로 둔다. SPA 세 개: 가입 뒤 확인 메일 안내, 로그인 화면의 "확인 메일 다시 받기", `/confirm-email` 화면
- 메일 아웃박스 — 계정 메일을 `mail_outbox`(마이그레이션 `AddMailOutbox`)에 넣고 Server 의 백그라운드(`MailOutboxWorker`)가 SMTP 로 보낸다. `UPDLOCK · READPAST` 로 잡아 여러 인스턴스에서도 한 통은 한 곳만, 잡은 동안 `Lease`(5분), 실패하면 30초부터 두 배씩 8번까지 다시 시도(`MailRetryPolicy`)한 뒤 포기, 보냈거나 포기하면 본문을 비운다. 구성 `Mail:Outbox`(`PollInterval` · `BatchSize` · `Lease`)
- 브라우저 테스트 `E2ETests`(Playwright for .NET 1.63, Chromium) — SPA 를 정적 빌드해 Server(Kestrel, 자체 서명 HTTPS)로 같은 출처 서빙, SPA 마다 같은 시나리오: 가입 검증 · 가입 · 로그아웃, 5회 실패 잠금, 메일 링크로 비밀번호 재설정, 소셜 계정 연결 · 로그인 · 끊기, OAuth 인가 코드(로그인 · 동의 화면 → 토큰). 실패하면 Playwright 트레이스를 남긴다
- SPA 세 개의 계정 화면 — 비밀번호 찾기 · 재설정(메일 링크), 내 계정(권한, 소셜 계정 연결 · 끊기), OAuth 동의(같은 authorize 요청을 허용 · 거부로 POST), 로그인 화면의 소셜 버튼(폼 POST)과 결과 안내, 로그인 뒤 `/connect/…` 로 돌아갈 때는 브라우저 이동. dev 서버가 `/connect` · `/.well-known` 도 프록시하고, Nuxt 프록시는 Host 를 바꾸지 않는다
- SPA 세 개의 로그인 화면 — `/login`(로그인 · 가입 전환, ProblemDetails 오류 · 검증 메시지, 잠금 안내), 상단 바의 로그인 상태 · 로그아웃, `returnUrl` 은 같은 출처 경로만. dev 서버가 `/api` 도 백엔드로 프록시한다. 인증 모듈 단위 테스트(Angular `AuthService`, SvelteKit · Nuxt `auth.ts`)
- Batch Job `PruneOAuthTokenJob` — OAuth 서버의 만료 · 폐기 토큰과 쓰이지 않는 동의를 매일 정리(보관 `RetentionDays` 14일, OpenIddict 정리 규칙). Common OAuth 도메인(`OAuthTokenBizService` · `IOAuthTokenEntityService`), EntityService 주입 허용 목록에 OpenIddict 관리자
- Bearer 토큰으로 API 호출 — 정책 스킴(`SessionOrBearer`)이 Bearer 헤더면 OpenIddict 검증, 아니면 세션 쿠키. 권한은 `RequestPermissions` 한 곳에서 — 사용자 토큰은 사용자 권한 ∩ scope, 클라이언트 토큰은 scope. 감사 주체는 사용자 토큰이면 그 사용자, 클라이언트 토큰이면 시스템(로그 scope `ClientId`). `/api/auth/me` 는 토큰이면 scope 와의 교집합, 클라이언트 토큰이면 403
- OAuth 2.0 인가 서버 + OpenID Connect(OpenIddict 7.7) — `/connect/authorize`(PKCE 필수, 로그인은 SPA 화면, Explicit 동의는 SPA `/consent` 와 영구 authorization) · `token`(인가 코드 · 리프레시 회전 · 클라이언트 자격 증명) · `userinfo` · `endsession`, 탐색 문서, `GET /api/oauth/consent`. scope 는 OIDC 표준과 권한 코드 카탈로그. 클라이언트는 구성(`Authentication:OAuthServer:Clients`)으로 기동할 때 동기화, 키는 `KeySource`(Certificates · Ephemeral). 저장소 `oauth_*`(마이그레이션 `AddOAuthServer`)
- 소셜 로그인 — Google · Kakao · Naver(구성 섹션이 있는 공급자만, `ClientId` · `ClientSecret` 필수). 연결된 계정만 로그인(자동 가입 없음), 연결은 로그인한 사용자가. `/api/auth/external` providers · `{provider}/login` · `{provider}/link`(POST 시작) · callback · logins · 끊기(마지막 수단 409 `LAST_LOGIN_METHOD_ERROR`). 에러 코드 `EXTERNAL_LOGIN_NOT_LINKED_ERROR`(AUTH003) · `EXTERNAL_LOGIN_IN_USE_ERROR`(AUTH004). docker compose 와 통합 테스트에 mock OAuth 서버(`docker/mock-oauth2-server.json`)
- 메일과 비밀번호 재설정 — `Common/Mail`(MailKit SMTP, 언제나 인증, 본문은 로그에 남기지 않음), `POST /api/auth/password/forgot`(항상 202) · `reset`(2시간 · 1회용 토큰, 400 `INVALID_TOKEN_ERROR` AUTH002, 성공 시 잠금 해제 · 다른 세션 1분 안에 무효). 필수 구성 `App:PublicOrigin` · `Mail:Smtp:*`(비밀값 `Mail:Smtp:Password`), docker compose 와 통합 테스트에 Mailpit, 템플릿이 고른 SPA 의 출처를 `App:PublicOrigin` 에 넣는다
- 권한 인가 — 사용자 → 그룹 → 역할 → 권한 코드(`user_group` · `user_group_member` · `role` · `user_group_role` · `role_permission`, 마이그레이션 `AddAuthorizationGroups` 가 기존 Administrator 역할 사용자를 `Administrators` 그룹으로 옮긴다). `[HasPermission(Permissions.…)]` 과 동적 정책 제공자, 판정 입구 `IPermissionEvaluator`(요청마다 서버 판정, 캐시 + 백플레인으로 즉시 반영), 관리 API `/api/authorization/groups` · `roles` · `permissions`(마지막 관리자 보호 409), `/api/auth/me` 가 실효 권한을 돌려준다. 계정 조회용 Account 도메인(`UserAccountBizService`)
- 리소스 기반 인가 샘플 — `ProductAuthorizationHandler` + Domain `ProductAccessRule`: 관리 권한이 있거나 자기 Draft 상품이면 삭제할 수 있다. 상품 응답에 `createdBy` 를 싣는다
- 여러 인스턴스의 캐시 즉시 무효화 — `HybridCache` 구현을 FusionCache 로 바꾸고(`AsHybridCache()`) Redis 백플레인을 붙인다. 한 인스턴스의 키 · 태그 무효화가 다른 인스턴스의 L1 에서도 곧바로 지워진다. `Cache:LocalExpiration` 은 없앤다(L1 · L2 공통 `Cache:Expiration`), 캐시 키는 `{KeyPrefix}cache:` 아래
- 인가 — 기본 정책은 로그인 필요(익명은 `[AllowAnonymous]` 로 명시), 관리자 정책 `Policies.Administrator`(Product 상태 변경 · 삭제), 규약 테스트로 역할 문자열 인가 금지
- CSRF 방어 — Fetch Metadata(`Sec-Fetch-Site: cross-site` 인 변경 요청 403), SameSite=Strict 쿠키와 겹쳐 둔다
- 로그인 — ASP.NET Core Identity + 쿠키(`__Host-session`, HttpOnly · Secure · SameSite=Strict), `/api/auth` register · login · logout · me, 5회 실패 시 30분 잠금(423 `ACCOUNT_LOCKED_ERROR`), 역할 `Administrator` 시드, 계정 테이블 `identity_*`(마이그레이션 `AddIdentity`)
- Data Protection 키를 Redis 에 저장 — 여러 인스턴스가 쿠키 · antiforgery 토큰을 함께 읽는다
- Batch 운영 대시보드 `/quartz`(Quartz.Dashboard) — Basic 인증 운영자 정책 뒤(정적 자산 포함), 계정 미설정 시 fail-closed, 다룰 Job 타입을 앱의 `Jobs` 로 제한
- Batch 수동 실행 웹훅 `POST /api/jobs/{Job}/trigger` — API 키 인증(상수 시간 비교, 기동 시 검증), 키별 허용 Job(403), 파라미터 화이트리스트(400), Quartz `TriggerJob` 으로 실행해 동시 실행 방지 · 실행 이력 적용, 202 + 추적 ID
- 본문 없는 4xx 응답도 ProblemDetails(`UseStatusCodePages`), 에러 코드 `UNAUTHORIZED_ERROR`(401, G015)
- 샘플 Job `DiscontinueStaleDraftJob` — 오래된 Draft 상품을 판매 종료(Domain `StaleDraftPolicy`, keyset 페이지, 페이지마다 트랜잭션, 웹과 같은 상태 전이 경로). 재실행 멱등을 Quartz 실행으로 확인
- 배치 앱 `Batch` — Quartz.NET 4.5(SQL Server 영속 저장소 · 클러스터 · 실행 이력), 스키마 마이그레이션 `AddQuartzScheduler`(`quartz` 스키마, 정본 DDL), `TracedJob`(추적 ID · 감사 주체 · 로그), 구성 기반 스케줄 `Batch:Jobs:{Job}`, 템플릿 선택지 `--batch`
- 캐시 — HybridCache(메모리 L1 + Redis L2), EntityService 전용 `EntityCache`(없는 값은 캐시하지 않음, 변경 시 태그 무효화를 커밋 뒤에 실행). 비밀값 `ConnectionStrings:Redis`, 설정 `Cache:*`, docker compose 에 Redis, 통합 테스트 fixture 를 `InfrastructureFixture`(SQL Server · Redis)로
- 느린 쿼리 · 요청 경고 — `SlowQueryInterceptor`(EF 명령), `SlowRequestMiddleware`(HTTP), 임계값 `Diagnostics:SlowQueryThreshold` · `SlowRequestThreshold`. 테스트에 `FakeLogger`(`Microsoft.Extensions.Diagnostics.Testing`)
- 논리 삭제 `ISoftDeletable` — `Remove` 를 인터셉터가 삭제 주체 · 시각을 채운 수정으로 바꾸고, 전역 쿼리 필터가 지워진 행을 뺀다. `DELETE /api/products/{id}`(204)
- 추가 전용 엔티티 기반 `BaseCreateAuditedEntity`(수정 · 삭제 시 예외)와 그 사용처인 상품 상태 이력(`product_status_history`, `GET /api/products/{id}/status-history`) — 상태가 바뀔 때 같은 트랜잭션에서 기록
- 열거형 외부 코드 — 멤버의 `[JsonStringEnumMemberName]` 이 JSON · 쿼리 바인딩 · DB 컬럼 공통 코드(`EnumCodes`, `StringEnumValueConverter`, 열거형 모델 바인더). 규약 테스트로 모든 멤버에 강제
- 에러 응답을 ProblemDetails 로 통일 — `code` · `divisionCode` 확장 필드, `ErrorCode` · `CodedException`(`ItemNotFoundException` · `ClientBadRequestException` · `ConflictException`), `GlobalExceptionHandler`, 5xx 는 고정 문구
- 추적 ID `X-Trace-Id` — 받은 값을 검증해 쓰거나 새로 만들고, 로깅 scope · 응답 헤더 · 에러 응답 `traceId` 에 싣는다(`TraceIdMiddleware`, `TraceIdContext`)
- 외부 API 클라이언트 골격 `AddApiClient<TClient, TOptions>` — 구성 검증, 표준 resilience(`Microsoft.Extensions.Http.Resilience`), 추적 ID 전파, 실패 → `ApiCallException`(502 `EXTERNAL_API_ERROR`). 샘플 `ExampleApiClient`
- 감사 필드 자동 기록 — `BaseEntity` · `BaseAuditedEntity`, `AuditSaveChangesInterceptor`, 감사 주체 `AuditorContext`(인증 주체 > 신뢰된 `X-User-Id` > 시스템 `0`), `Audit:TrustUserHeader`(기본 false)
- Product 샘플 — Common 의 공유 `ProductBizService` · `ProductStatusTransition`(Domain) · `IProductEntityService`, `IMainTransaction`, 마이그레이션 `Initial`, Server 의 `/api/products` (GET · POST · PUT status). 열거형은 JSON 에서 이름 문자열
- `dotnet-ef` 로컬 도구(`dotnet-tools.json`), 단위 테스트용 NSubstitute
- 규약 테스트(`UnitTests/Conventions/`) — 계층별 주입 허용 목록, Controller 는 Model 만, 접미사 ↔ 네임스페이스, Model · Dto · 매퍼 · 엔티티 선언, Domain 순수성. README 「코딩 규약」
- 게이트웨이 뒤 내부 API 앱 `InternalApi` — Server 와 같은 Common 을 쓰고 SPA 를 서빙하지 않는다. 템플릿 선택지 `--internalApi`(기본 true)

### Changed
- 프레임워크가 정한 상태의 응답도 그 상태의 코드로 — 405 · 406 · 413 · 415 · 503 은 400 코드(G001)이거나 500 이었다. `ErrorCode` 에 `SERVICE_UNAVAILABLE_ERROR`(G016) · `METHOD_NOT_ALLOWED_ERROR`(G017) · `NOT_ACCEPTABLE_ERROR`(G018) · `PAYLOAD_TOO_LARGE_ERROR`(G019) · `UNSUPPORTED_MEDIA_TYPE_ERROR`(G020)를 두고 `FromStatus` 가 고른다. `BadHttpRequestException`(요청 크기 초과 등)은 그 상태의 코드와 고정 문장(예외 메시지는 내보내지 않는다). 코드가 없는 상태는 4xx 400 · 5xx 500 코드와 그 상태로 — 상태와 코드가 어긋난 응답은 없다. 코드 값은 Spring 형제와 같다
- 판매 전(Draft) 상품은 작성자와 `products.manage` 보유자만 본다 — 상품 목록에서 빠지고, 단건 · 상태 이력 · 삭제는 404(남의 Draft 삭제는 403 → 404). 권한은 컨트롤러가 권한 정책으로 판정하고(Bearer 토큰은 scope 교집합), 규칙은 Domain `ProductAccessRule.CanView`. 정책 이름 도우미 `HasPermissionAttribute.PolicyNameOf`. InternalApi · Batch 는 그대로 모두 본다
- 메일 전송을 Mail 도메인의 클라이언트 계층으로 — `IMailSender` · `SmtpMailSender` → `IMailClient` · `SmtpMailClient`(`Mail.Clients`), `OutgoingMail` → `OutgoingMailDto`. Identity 계정 메일(`IdentityEmailSender`)은 아웃박스에 넣는다
- SPA 세 개의 화면을 다듬었다 — 의존성 없는 공통 CSS(카드형 계정 화면, 상단 바, 버튼 · 입력, 공급자 색 소셜 버튼, 알림, 라이트 · 다크), 화면 문구를 자연스러운 한국어로(`lang="ko"`, 화면별 제목), 검증 오류는 같은 문장을 한 번만, 로그인 화면에서는 상단 로그인 버튼을 숨긴다
- 사용자에게 보이는 서버 문구를 자연스러운 한국어로 — 로그인 실패 · 잠금 · 재설정 링크 · 마지막 로그인 수단 메시지, 비밀번호 규칙 · 이메일 중복 같은 Identity 오류(`KoreanIdentityErrorDescriber`, 코드는 그대로), 재설정 메일, 동의 화면의 scope · 권한 설명, 소셜 공급자 표시 이름(카카오 · 네이버)
- 업무 코드를 도메인 패키지로 — 네임스페이스는 `{프로젝트}.{도메인}.{계층}`(`Common.Product.Persistence.Services`), 공통 기반 영역에는 abstract 기반 타입만. 규약 테스트 `DomainConventionTests`(다른 도메인의 영속 계층 참조 금지) · `TableNamingConventionTests`(테이블은 클래스 이름의 snake_case, 예약어 금지)
- 최소 API 의 검증 실패(`HttpValidationProblemDetails`)도 `NOT_VALID_ERROR` 로 분류
- 프로젝트를 공유·배포 단위로 재편 — 빈 `ApplicationCore` · `Infrastructure.*` 를 지우고 공유 라이브러리 `Common` 을 둔다. `AppDbContext`(internal) 와 비밀값 출처 구성(`AddSecretSource<TUserSecrets>()`)이 `Common` 으로 옮겨졌다
- 계층 `Controller → MappingService → BizService → EntityService` 를 도입하고 WeatherForecast 를 이 흐름으로 옮겼다(응답 JSON 은 같다). 계층 서비스는 `AddLayeredServices` 가 이름 접미사로 등록한다
- Mapperly 엄격 모드 — 대상 누락(RMG012)·빈 매핑(RMG066)은 빌드 오류, 속성 null 불일치는 런타임 예외
- 조회 기본 추적 모드를 NoTracking 으로

### Removed
- Identity 역할(`identity_role` · `identity_user_role` · `identity_role_claim`, `ApplicationRole`), `Roles` · `Policies.Administrator` — 인가 도메인의 그룹 · 역할 · 권한으로 바뀌었다
- 쓰지 않던 `LanguageExt.Core` · `FluentValidation` 패키지
### Fixed
- 본문 없는 4xx 상태 응답(401 · 403 · 404 · 405 · 415, 컨트롤러의 `NotFound()` · `Forbid()`, 코드가 없는 418 → 400)에 `detail` 이 없던 문제 — 이제 `CustomizeProblemDetails` 가 상태별 사용자 문장(`ErrorMessages.ForStatus`)을 채운다. 검증 실패는 `errors`, 5xx 는 여전히 `detail` 이 없다. 401 · 403 문장은 SPA 의 대비 문장과 같아 화면 문구는 그대로다
- 검증 응답 `errors` 에 .NET 기본 문구가 나가던 문제 — JSON 입력 오류(「The JSON value could not be converted to System.Decimal. Path: $.price …」), 필수 속성 누락(타입 이름), 영어 DataAnnotations 문구, 열거형 바인더의 C# 타입 이름을 SPA 가 필드 오류로 그대로 보였다. 이제 `AddSkeletonWeb()` 이 한국어 사용자 문장으로 바꾼다(`KoreanModelBindingMessages` · `KoreanValidationMetadataProvider` · `UserFacingValidationResponse`, `PostConfigure`). 암묵 required 는 끈다 — 입력 모델은 `[Required]` 를 명시한다
- `/api` 아래 없는 경로의 GET 이 SPA 화면(`index.html` 200)을 받던 문제 — 이제 SPA 폴백은 `/api` 밖 경로에만 응답하고, `/api` 아래 없는 경로는 404 `NOT_FOUND_ERROR` ProblemDetails 다. 메서드 불일치의 405 는 그대로다
- 브라우저 테스트의 공통 준비(`E2EFixture`)가 실패하면 테스트마다 정리 실패(`NullReferenceException`)가 하나씩 더 잡히던 문제 — 만들지 못한 브라우저 · Playwright · 메일함까지 정리하려다 멈춰, 실패 수가 두 배가 되고 컨테이너 정리도 건너뛰었다. 이제 만든 것만 정리해 원래 오류만 보인다
- SPA 세 개의 관리 화면이 그룹을 만든 뒤 새 그룹을 열지 못하면 오류와 "그룹을 만들었어요." 안내를 함께 보이던 문제 — 그룹을 여는 요청의 실패를 안쪽에서 삼켜, 바깥은 성공한 줄 알았다. 이제 오류만 보이고, 새 그룹은 목록에 있어 다시 열 수 있다. E2E `RequestFailureTests`
- SPA 세 개의 화면이 처음 불러오는 요청 하나의 실패에 멈추던 문제 — 내 계정 · 관리 · 동의 화면은 현재 사용자 조회가 실패하면 제목만 남거나 "불러오는 중"이 계속됐고, 연결된 계정 · 2단계 인증 · 패스키 절은 빈 채로, 날씨는 "불러오는 중"으로, 상단 바는 로그인 버튼 없이 남았다. 로그아웃 실패는 처리되지 않은 예외였다. 이제 본문 · 그 절에 오류를 알리고(로그인했는지 모를 때는 로그인 화면으로 보내지 않는다), 상단 바는 로그인 버튼을 보이고, 로그아웃 실패는 상단 바 아래에 알린다. 로그인 화면의 2단계 인증 대기 조회는 만료(401)만 "로그인 시간이 지났어요"로 보고 그 밖의 실패는 일반 오류로 알린다. E2E `RequestFailureTests`
- CI 의 브라우저 테스트가 가끔 실패하던 문제 — 통합 테스트와 동시에 돌면, 컨테이너가 뜨고 내릴 때 러너의 네트워크 인터페이스가 바뀌어 Chromium 이 진행 중인 요청을 `net::ERR_NETWORK_CHANGED` 로 끊었다. 솔루션 전체 테스트는 `--max-parallel-test-modules 1` 로 프로젝트를 하나씩 돌린다(CI · README · CLAUDE.md)
- SPA 세 개의 로그인 화면이 준비 요청 하나의 실패에 멈추던 문제 — 현재 사용자 조회(`/api/auth/me`)가 실패하면 초기화가 멈춰 소셜 로그인 버튼을 아예 불러오지 않았고, 공급자 목록 요청이 실패하면 버튼이 안내 없이 사라졌다. 이제 현재 사용자를 못 읽으면 로그인 안 된 것으로 보고 이어 가고, 공급자 목록을 못 받으면 "소셜 로그인 목록을 불러오지 못했어요" 를 알린다. E2E `LoginPageTests` 가 두 요청을 500 으로 바꿔 확인한다
- OAuth 오류 설명(`error_description`)을 자연스러운 한국어로 — "로그인이 필요해요." · "사용자가 접근을 허용하지 않았어요." 등
- OIDC `email_verified` — 이메일 확인 기능 전에는 userinfo 에서 늘 false 였고, id_token 에는 아예 없었다. 이제 확인한 계정만 로그인하므로 userinfo 와 id_token(email scope) 모두 true 를 싣는다
- OAuth 탐색 문서가 처리하지 않는 `prompt` 값까지 광고하던 문제 — `prompt_values_supported` 를 `none` · `login` · `consent` 로 줄이고, `login`(세션을 끊고 다시 로그인)과 `consent`(이미 허락했거나 Implicit 이어도 동의 화면)를 실제로 처리한다. `select_account` 는 `invalid_request`
- cross-site 로 막은 OAuth 엔드포인트(`/connect/*`) 요청이 ProblemDetails 403 을 받던 문제 — OAuth 오류 형식(RFC 6749: 400 `{"error":"invalid_request","error_description":…}`)으로 답한다
- 돌아갈 주소(returnUrl) 검사를 탭 · 줄바꿈으로 우회하는 오픈 리다이렉트 — 브라우저는 주소의 탭 · 줄바꿈을 지우므로 `/\t/evil.example` 이 `//evil.example` 로 갔다. 소셜 로그인 콜백(`SafeLocalPath`)과 SPA 세 개의 `safeReturnUrl` 이 공백 · 제어 문자가 든 주소를 거절한다
- Identity 사용자 토큰(복구 코드 · 인증 앱 키 등)을 고쳐 쓰면 저장되지 않던 문제 — `AppDbContext` 의 NoTracking 기본값 때문에 기본 저장소가 찾은 토큰이 추적되지 않았다. `ApplicationUserStore` 가 토큰 조회만 추적 조회로 한다

### Security
- 4xx 경고 로그에 요청 내용이 남던 문제 — 전역 예외 핸들러가 4xx 에도 예외 객체를 로그에 넘겨, 최소 API 바인딩 실패(`Failed to bind parameter "int id" from "…"`)의 입력값과 예외 메시지가 로그에 남았다. 이제 4xx 로그는 에러 코드와 사용자 문장만 남긴다(5xx 는 그대로 예외를 남긴다). 패스키 등록 확인 실패 로그도 예외 메시지 대신 실패 종류(예외 타입 이름)만 남긴다
- 5xx 응답에 앱이 직접 준 `detail` 이 그대로 나가던 문제 — `Problem(detail: …, statusCode: 500)` · `TypedResults.Problem(…)` 의 내부 문장이 응답에 실렸다. 이제 `CustomizeProblemDetails` 가 5xx 의 `detail` 을 지운다(`NormalizeDetail`). 또 `Accept` 가 JSON 을 받지 않는 요청(`text/html` 만)에는 기본 서비스가 쓰지 못해 최소 API 가 이 정규화와 코드 없이 원래 객체를 썼다 — `IProblemDetailsService` 를 `ProblemDetailsDispatcher` 로 바꿔 그때도 같은 정규화를 거친 ProblemDetails 로 쓴다
- 2단계 인증 코드는 한 번만 쓰인다 — Identity 기본 공급자는 받아들인 코드를 기록하지 않아, 같은 인증 앱 코드(약 2분 30초) · 메일 코드를 시간 안에 다른 브라우저에서 다시 내도 로그인됐다. 인증 앱은 통과한 시간 단계를 기억해 그 단계와 그보다 이른 코드를 받지 않고(형제 스켈레톤과 같은 규칙), 메일은 받아들인 코드를 코드를 만드는 값(modifier)에 넣어, 쓴 코드는 더는 맞지 않고 곧바로 다시 받은 코드는 새 코드다(`SingleUseTwoFactorTokenProviders`, 사용자 토큰 `LastAuthenticatorStep` · `LastEmailCode`). 동시에 온 같은 코드는 사용자 `ConcurrencyStamp` 로 하나만 들어간다. 인증 앱 등록 확인에 쓴 코드로도 바로 로그인하지 못한다

## [0.1.0] - 2026-10-15

### Added
- ASP.NET Core 10 Web API + SPA 솔루션 (`.slnx`, 중앙 패키지 관리, `global.json`)
- SPA 클라이언트 셋 — Angular 22 · SvelteKit 3 · Nuxt 4 — 와 서버 csproj `SpaClient` 속성 전환
- 비밀값 출처 프로파일 Local · Aws · Azure · Gcp (`SecretSourceExtensions`), `ConnectionStrings:Default` 누락 시 기동 실패
- Local 용 `docker-compose.yml` (SQL Server 2022), `/health` DB 헬스 체크
- 내장 OpenAPI 문서 + Scalar UI (`OpenApi:Enabled`)
- 테스트 3분류 — UnitTests · FunctionalTests(`WebApplicationFactory`) · IntegrationTests(Testcontainers SQL Server · LocalStack) — xUnit v3 + Microsoft.Testing.Platform
- `dotnet new aspnet-spa-skeleton` 템플릿 (`--frontend angular|sveltekit|nuxt|all`)
