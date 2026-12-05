window.estarelqMediaSession = {

    start: async function (token) {

        if (typeof token !== "string" || !token.trim()) {
            return false;
        }

        try {
            const previousSessionEnded =
                await window.estarelqMediaSession.end();

            if (!previousSessionEnded) {
                return false;
            }

            const response = await fetch(
                "/api/media-session/start",
                {
                    method: "POST",
                    credentials: "same-origin",
                    cache: "no-store",
                    headers: {
                        "Authorization": "Bearer " + token
                    }
                }
            );

            return response.ok;

        } catch {

            return false;

        }
    },

    end: async function () {

        try {

            const response = await fetch(
                "/api/media-session/end",
                {
                    method: "POST",
                    credentials: "same-origin",
                    cache: "no-store",
                    headers: {
                        "X-Estarelq-Media-Session": "end"
                    }
                }
            );

            return response.ok;

        } catch {

            return false;

        }
    }
};
