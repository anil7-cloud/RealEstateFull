export async function startCheckout(ticket, billing) {
    const allowedOrigins = [
        "http://127.0.0.1:5198",
        "https://realestatefull.onrender.com"
    ];

    if (!allowedOrigins.includes(window.location.origin)) {
        return { status: 403 };
    }

    if (typeof ticket !== "string" ||
        !/^[A-F0-9]{64}$/.test(ticket)) {
        return { status: 400 };
    }

    const response = await fetch(
        "/api/payment-orders/browser-checkout",
        {
            method: "POST",
            mode: "same-origin",
            credentials: "omit",
            redirect: "error",
            cache: "no-store",
            referrerPolicy: "no-referrer",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({ ticket, billing })
        }
    );

    if (!response.ok) {
        return { status: response.status };
    }

    const result = await response.json();

    return {
        status: response.status,
        paymentPageUrl: result.paymentPageUrl
    };
}
