---
title: voxt
slug: voxt
summary: 단축키를 누른 채 말하면 받아쓴 텍스트를 입력 중이던 창에 붙여 넣는, 로컬 음성 인식 받아쓰기 앱
period: 2026 - 현재
role: 기획 및 개발
stack: [csharp, dotnet, avalonia, onnxruntime]
links:
  github: https://github.com/LOONACIA/voxt
thumbnail: thumbnail.png
featured: false
order: 2
draft: false
---
## 개요

AI 에이전트에게 프롬프트를 말로 입력하려고 만든 Windows 받아쓰기 앱. 단축키를 누른 채 말하고 떼면, 받아쓴 텍스트를 입력하던 창에 붙여 넣는다. 프롬프트뿐 아니라 채팅, 메일, 문서, 검색창 등 텍스트를 입력하는 곳이면 어디서든 쓸 수 있다.

- 음성 인식 모델은 [Cohere Transcribe 2](https://huggingface.co/CohereLabs/cohere-transcribe-2.0)를 쓴다. 한 문장 안에 한국어와 영어를 섞어 말해도 된다.
- 음성 인식은 이 PC나 같은 네트워크의 다른 컴퓨터에서 돌린다. 녹음을 인터넷 서비스로 보내지 않는다.

## 만든 계기

긴 프롬프트를 매번 손으로 치기 번거로웠고, 손목 통증까지 겹쳐 음성 인식 앱을 쓰기 시작했다. 그런데 에이전트를 매일같이 쓰다 보니 무료 버전 한도에 자주 막혔다. 음성 인식 모델을 PC에서 로컬로 돌리면 어떨까 싶어 클로드 코드와 함께 만들었다.

## 구성

- **앱**: Avalonia로 만든 트레이 앱. 녹음·변환 상태는 포커스를 가져가지 않는 작은 오버레이로 보여 준다. 길게 눌러 말하기와, 한 번 눌러 시작하고 다시 눌러 끝내는 핸즈프리 모드를 지원한다.
- **원격 서버**: 다른 컴퓨터에서 음성 인식 서버를 돌리고 여러 PC가 함께 쓸 수 있다. Windows는 CPU로, Apple Silicon Mac은 GPU(Metal)로 변환하므로 GPU 없는 노트북에서도 Mac 서버를 통해 큰 모델(2.0)을 쓸 수 있다.
- **모델**: `2.0`(2B, 약 2.3GB)과 `nano`(450M) 중에서 고른다. 모델은 릴리스에 포함하지 않고 첫 실행 때 Hugging Face에서 내려받는다.
