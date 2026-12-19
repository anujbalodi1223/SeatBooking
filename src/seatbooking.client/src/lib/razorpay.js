const CHECKOUT_URL = 'https://checkout.razorpay.com/v1/checkout.js'

let loading = null

function loadCheckout() {
  if (window.Razorpay) return Promise.resolve()

  loading ??= new Promise((resolve, reject) => {
    const script = document.createElement('script')
    script.src = CHECKOUT_URL
    script.onload = resolve
    script.onerror = () => {
      loading = null
      reject(new Error('Could not load Razorpay. Check your internet connection.'))
    }
    document.body.appendChild(script)
  })

  return loading
}

// Opens the Razorpay popup. Resolves with the payment ids on success,
// resolves with null if the user closes the popup.
export async function openRazorpayCheckout(order) {
  await loadCheckout()

  return new Promise((resolve, reject) => {
    const checkout = new window.Razorpay({
      key: order.keyId,
      order_id: order.orderId,
      amount: order.amountInPaise,
      currency: order.currency,
      name: 'SeatBooking',
      description: order.description,
      prefill: { name: order.customerName, email: order.customerEmail },
      theme: { color: '#6d28d9' },
      handler: (response) =>
        resolve({
          razorpayOrderId: response.razorpay_order_id,
          razorpayPaymentId: response.razorpay_payment_id,
          razorpaySignature: response.razorpay_signature,
        }),
      modal: { ondismiss: () => resolve(null) },
    })

    checkout.on('payment.failed', (response) => reject(new Error(response.error?.description || 'Payment failed.')))
    checkout.open()
  })
}
