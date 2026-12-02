// 입력 편의 기능 (모든 페이지 공통)
// Blazor가 화면을 다시 그려도 동작하도록 document 단위 이벤트 위임으로 처리한다.
//
// 1. data-enter-click : 입력 후 엔터를 누르면 같은 영역(부모 요소)의 버튼을 클릭
//                       (EditForm 안에 있어도 폼 전체가 제출되지 않도록 기본 동작 차단)
// 2. maxlength        : 입력 길이가 최대치에 도달하면 다음 입력칸으로 포커스 이동
//                       (data-no-auto-next가 있는 입력칸은 제외)
// 3. data-phone       : 전화번호를 숫자만 최대 11자리로 받아 000-0000-0000 형식으로 자동 변환

(function () {
    "use strict";

    // ─── 1. 엔터로 버튼 클릭 ─────────────────────────────────────────────
    document.addEventListener("keydown", function (e) {
        var input = e.target;
        if (e.key !== "Enter" || !input.matches || !input.matches("input[data-enter-click]")) return;
        // 한글 조합 중 엔터는 무시 (조합 완료용 엔터)
        if (e.isComposing || e.keyCode === 229) return;

        e.preventDefault();
        var button = input.parentElement && input.parentElement.querySelector("button");
        if (button) clickWhenEnabled(button, 10);
    });

    /**
     * 버튼이 활성화되면 클릭.
     * 마지막 입력이 서버(Blazor)에 반영되기 전에는 버튼이 아직 비활성 상태일 수 있으므로
     * 100ms 간격으로 최대 attempts번(약 1초) 다시 확인한다.
     */
    function clickWhenEnabled(button, attempts) {
        if (!button.isConnected) return;
        if (!button.disabled) { button.click(); return; }
        if (attempts > 0) setTimeout(function () { clickWhenEnabled(button, attempts - 1); }, 100);
    }

    // ─── 2, 3. 입력 처리 ────────────────────────────────────────────────
    document.addEventListener("input", function (e) {
        var input = e.target;
        if (!input.matches || !input.matches("input")) return;

        if (input.hasAttribute("data-phone")) formatPhone(input);

        var max = input.maxLength;
        if (max > 0 && input.value.length >= max && !input.hasAttribute("data-no-auto-next")) {
            focusNextInput(input);
        }
    });

    /** 숫자만 남기고 11자리까지 000-0000-0000 형식으로 변환 (10자리는 000-000-0000) */
    function formatPhone(input) {
        var digits = input.value.replace(/\D/g, "").slice(0, 11);
        var formatted;

        if (digits.length < 4) formatted = digits;
        else if (digits.length < 8) formatted = digits.slice(0, 3) + "-" + digits.slice(3);
        else if (digits.length === 10) formatted = digits.slice(0, 3) + "-" + digits.slice(3, 6) + "-" + digits.slice(6);
        else formatted = digits.slice(0, 3) + "-" + digits.slice(3, 7) + "-" + digits.slice(7);

        if (input.value !== formatted) input.value = formatted;
    }

    /** 문서 순서상 다음에 있는 입력 가능한 칸으로 포커스 이동 */
    function focusNextInput(current) {
        var selector = "input:not([type=hidden]):not([disabled]):not([readonly]), select:not([disabled]), textarea:not([disabled])";
        var fields = Array.prototype.filter.call(document.querySelectorAll(selector), function (el) {
            return el.offsetParent !== null; // 화면에 보이는 칸만
        });

        var index = fields.indexOf(current);
        if (index >= 0 && index < fields.length - 1) fields[index + 1].focus();
    }
})();

// ─── 로그인 실패 시 아이디 유지 ──────────────────────────────────────────
// 로그인은 서버 POST 후 /login?error=... 로 다시 돌아오므로 입력값이 모두 사라진다.
// 아이디는 URL에 남기지 않기 위해 탭 단위 저장소(sessionStorage)에 잠시 보관했다가 복원하고,
// 비밀번호 칸에 포커스를 준다. (Login 컴포넌트의 OnAfterRenderAsync에서 restore 호출)
window.visitHubLogin = (function () {
    "use strict";

    var KEY = "visithub:loginId";

    // 로그인 폼 제출 직전에 아이디 보관 (form[data-remember-login])
    document.addEventListener("submit", function (e) {
        var form = e.target;
        if (!form.matches || !form.matches("form[data-remember-login]")) return;

        var loginId = form.querySelector("input[name=loginId]");
        try { sessionStorage.setItem(KEY, loginId ? loginId.value : ""); } catch (err) { /* 무시 */ }
    }, true);

    return {
        /**
         * 로그인 페이지 표시 후 호출.
         * keepLoginId가 true(아이디/비밀번호 오류 등)이면 보관한 아이디를 채우고 비밀번호 칸에 포커스,
         * 아니면 보관값을 지우고 아이디 칸에 포커스.
         */
        restore: function (keepLoginId) {
            var loginId = document.getElementById("loginId");
            var password = document.getElementById("password");
            if (!loginId || !password) return;

            var saved = null;
            try {
                saved = sessionStorage.getItem(KEY);
                if (!keepLoginId) sessionStorage.removeItem(KEY);
            } catch (err) { /* 무시 */ }

            if (keepLoginId && saved) {
                loginId.value = saved;
                password.value = "";
                password.focus();
            } else {
                loginId.focus();
            }
        }
    };
})();
