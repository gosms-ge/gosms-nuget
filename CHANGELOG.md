## [6.3.0](https://github.com/gosms-ge/gosms-nuget/compare/v6.2.3...v6.3.0) (2026-12-13)

### Features

* add public blacklist API ([edeca5e](https://github.com/gosms-ge/gosms-nuget/commit/edeca5e90d61b39f4eb9ef27adbfb50566fbc604))
* send SDK User-Agent header ([3216866](https://github.com/gosms-ge/gosms-nuget/commit/32168664bdfde1956b14dc8c310b32f0fae44980))

### Bug Fixes

* honour cancellation within a page and cap batch reads ([33bea3e](https://github.com/gosms-ge/gosms-nuget/commit/33bea3e1131a24313a6a4179b5df1b3f4b651a8a))
* keep the /api base path when building request URLs ([0a898ca](https://github.com/gosms-ge/gosms-nuget/commit/0a898cac7f52aa955dae9c8aeef6ad519945e799))

### Other Changes

* run the suite against the netstandard2.0 build as well ([2b85c3a](https://github.com/gosms-ge/gosms-nuget/commit/2b85c3a53b069964033799e27c92fb99b56196e8))

## [6.2.3](https://github.com/gosms-ge/gosms-nuget/compare/v6.2.2...v6.2.3) (2026-12-13)

### Other Changes

* pin smoke versions, retry 5xx API errors, verify the release in release.yml ([78d8cde](https://github.com/gosms-ge/gosms-nuget/commit/78d8cde213a136b458a85f1b184d80130b9f0055))
* add live smoke test before publish and daily ([02febec](https://github.com/gosms-ge/gosms-nuget/commit/02febec72f768b8b83ff601dd7974bc8fc55f524))

## [6.2.2](https://github.com/gosms-ge/gosms-nuget/compare/v6.2.1...v6.2.2) (2026-12-13)

### Other Changes

* publish to NuGet with Trusted Publishing ([46ddac8](https://github.com/gosms-ge/gosms-nuget/commit/46ddac8937d5bfdf321c8a4edf4096f2649f99c3))

## [6.2.1](https://github.com/gosms-ge/gosms-nuget/compare/v6.2.0...v6.2.1) (2026-12-13)

### Bug Fixes

* keep the /api base path when building request URLs ([ff4021e](https://github.com/gosms-ge/gosms-nuget/commit/ff4021e17859b25d48f4d1bf7e991d979af4533b))

### Other Changes

* link GitHub releases from the NuGet package release notes ([fe5e567](https://github.com/gosms-ge/gosms-nuget/commit/fe5e56773e97d7375e9f5f09f7d2cedd15b90cfe))

## [6.2.0](https://github.com/gosms-ge/gosms-nuget/compare/v6.1.1...v6.2.0) (2026-03-03)

### Features

* add OTP rate limit handling and improve error response handling ([7a067fe](https://github.com/gosms-ge/gosms-nuget/commit/7a067fe40f2cfc0246e8b838f8e77a1fb56647f2))

### Other Changes

* correct repository URL in project file ([98662d5](https://github.com/gosms-ge/gosms-nuget/commit/98662d5c98f1cf054f05f42d7fab4dc8dbe818bd))

## [Unreleased]

### Added

- **OTP Rate Limit Headers**: `SendOtpAsync()` and `VerifyOtpAsync()` now return rate limit information via the `RateLimitInfo` property on `OtpSendResponse` and `OtpVerifyResponse`.
- **`RateLimitInfo` class** (`GoSMSCore.Models.RateLimitInfo`): New model with `Limit`, `Remaining`, and `RetryAfter` properties, extracted from `X-RateLimit-Limit`, `X-RateLimit-Remaining`, and `Retry-After` response headers.
- **`RetryAfter` on `GoSmsApiException`**: When the API returns error codes `109` (TooManyRequests) or `110` (AccountLocked), `RetryAfter` contains the lockout duration in seconds.

### Changed

- Internal `PostAsync<T>()` method now extracts rate limit headers from HTTP responses (no public API impact for non-OTP methods).

## [6.1.1](https://github.com/gosms-ge/gosms-nuget/compare/v6.1.0...v6.1.1) (2026-02-22)

### Other Changes

* add build step and update pack command in release workflow ([9e02213](https://github.com/gosms-ge/gosms-nuget/commit/9e02213e2a7aa5ee18d5ac140e30944258348a07))

# Changelog

## [6.1.0](https://github.com/gosms-ge/gosms-nuget/compare/...v6.1.0) (2026-02-22)

### Features

* rewrite SDK v6 ([8813423](https://github.com/gosms-ge/gosms-nuget/commit/88134235028922f14ad7e5af28fabcbcbfca8603))

### Other Changes

* 5.1.1 ([70d3bb1](https://github.com/gosms-ge/gosms-nuget/commit/70d3bb1dd95686a2b01af3b1b060ae6ce2d889a4))
* Update GoSmsService.cs ([a5dc806](https://github.com/gosms-ge/gosms-nuget/commit/a5dc80653859e462344289cea0b8239b3382b883))
* Update README.md ([842221d](https://github.com/gosms-ge/gosms-nuget/commit/842221d916510326845ea7b0b5fa6ebc3432e1d6))
* Update README.md ([e76c99e](https://github.com/gosms-ge/gosms-nuget/commit/e76c99e407c21b6be23e76dd6e7228f8d35448b0))
* Update README.md ([09bbfb9](https://github.com/gosms-ge/gosms-nuget/commit/09bbfb99b817f3bc89e56757d5657a4a7c058c56))
* Add files via upload ([20ff6ef](https://github.com/gosms-ge/gosms-nuget/commit/20ff6ef061ead4c802a3c1eef808df213a9f30ab))
* Refactoring ([5b9f4e6](https://github.com/gosms-ge/gosms-nuget/commit/5b9f4e6ddf381fdd8d865dcd8a9c794297d83979))
* SendOTP Method ([98bd4f0](https://github.com/gosms-ge/gosms-nuget/commit/98bd4f06e0c8200692b2854d28e17bbcf73af17a))
* Developing OTP ([19dd92e](https://github.com/gosms-ge/gosms-nuget/commit/19dd92eb700293cc27bf54630106252030ab6186))
* remove Properties folder ([a32edd6](https://github.com/gosms-ge/gosms-nuget/commit/a32edd6338d493be69abd320b6779ddfafbaf04b))
* remove .vs folder ([2d22324](https://github.com/gosms-ge/gosms-nuget/commit/2d2232468817974676ddb5c2efe1a3d85b049b6a))
* Update SendToMany & SentToManyAsync methods with delay in millisecods ([d61a079](https://github.com/gosms-ge/gosms-nuget/commit/d61a07980e911e46abfb5136a8b05b4eecc4165e))
* Update SendToMany & SentToManyAsync methods with delay in millisecods ([f661c65](https://github.com/gosms-ge/gosms-nuget/commit/f661c651d8e6922b0c3dd272f16a465af2f652b4))
* delete old nupkg ([f839cb0](https://github.com/gosms-ge/gosms-nuget/commit/f839cb0c90f52ebd57bbf340d641000e7bb671ff))
* FINISHED ([d804f85](https://github.com/gosms-ge/gosms-nuget/commit/d804f8589dc4e845e58664e212c5ee91f3999b8b))
* Add Sent & Delivery Events ([9935be7](https://github.com/gosms-ge/gosms-nuget/commit/9935be7e0dc6294ce8e919fe2d49d3f104a6967b))
* Remove Properties Folder ([9a88e03](https://github.com/gosms-ge/gosms-nuget/commit/9a88e03ac5204d01f524166dfbd79ab43e75bab1))
* Remove Bin & Obj Folder ([cc0ecd7](https://github.com/gosms-ge/gosms-nuget/commit/cc0ecd7105dc103cb8031262a201b4ad0b7e8619))
* Remove Bin & Obj Folder ([0fb2dbe](https://github.com/gosms-ge/gosms-nuget/commit/0fb2dbedfca25a407a137604cebd900470227f0e))
* GoSMS Core Library ([4465148](https://github.com/gosms-ge/gosms-nuget/commit/4465148b8e56f51b4bd00883c806f0af2d5afffe))
* GoSMS Core Library ([38d96ce](https://github.com/gosms-ge/gosms-nuget/commit/38d96cebfcded40d6d878cca4d0bc8494a22a6f4))
* Add gitignore ([453a65f](https://github.com/gosms-ge/gosms-nuget/commit/453a65f7091dde6af4e4dd4c22530da8af0a54f1))
* Init Repository ([05fb90b](https://github.com/gosms-ge/gosms-nuget/commit/05fb90beed16ea312ab0b5089e3c173cfb123ddf))

